using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Patterns {

  /// <summary>Takes one option of every dimension: any of those that were issued least, so all of them get their turn.</summary>
  /// <param name="TodoId">What it is for. 0 when the owner draws in the app.</param>
  public record GetNextDrawCommand(int PatternId, int TodoId = 0, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<DrawDto>;

  /// <param name="ProducedItemId">What was made from it, 0 for none.</param>
  public record AcceptDrawCommand(int DrawId, int ProducedItemId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<DrawDto>;

  /// <summary>Puts a draw aside and returns another one. What it had still counts as issued, so it doesn't come straight back.</summary>
  public record RejectDrawCommand(int DrawId, int TodoId = 0, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<DrawDto>;

  /// <param name="Values">The option that was drawn for each dimension.</param>
  public record DrawDto(int DrawId, string Name, int PatternId, string Pattern, string Status, IReadOnlyDictionary<string, string> Values, string Message);

  public class DrawCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<GetNextDrawCommand, DrawDto>, IRequestHandler<AcceptDrawCommand, DrawDto>, IRequestHandler<RejectDrawCommand, DrawDto> {

    private const int FirstRank = 100;                             // of the drawn properties. The draw's own are far above it

    public async Task<DrawDto> Handle(GetNextDrawCommand request, CancellationToken cancellationToken) {
      var addedBy = await AddedBy(request.TodoId, cancellationToken);
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var (pattern, draw) = await Draw(request.PatternId, request.TodoId, addedBy, request.CommandId, cancellationToken);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([pattern.Id]), cancellationToken);
      return Describe(pattern, draw, Next);
    }

    public async Task<DrawDto> Handle(RejectDrawCommand request, CancellationToken cancellationToken) {
      var addedBy = await AddedBy(request.TodoId, cancellationToken);
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var rejected = await LoadUndecided(request.DrawId, cancellationToken);
      var (pattern, draw) = await Draw(rejected.ParentId ?? 0, request.TodoId, addedBy, request.CommandId, cancellationToken);
      SetStatus(rejected, AItemType.DrawRejected, request.CommandId);
      rejected.SetProp(Cx.ItReplacedBy, draw.Id.ToString());
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([pattern.Id]), cancellationToken);
      return Describe(pattern, draw, $"{rejected.Name} was rejected, and this one replaces it. {Next}");
    }

    public async Task<DrawDto> Handle(AcceptDrawCommand request, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var draw = await LoadUndecided(request.DrawId, cancellationToken);
      if (request.ProducedItemId != 0) {
        var produced = await context.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == request.ProducedItemId && !i.IsArchived, cancellationToken)
          ?? throw new InvalidOperationException($"The produced item {request.ProducedItemId} was not found. Give 0 if there is none.");
        draw.SetProp(Cx.ItProduced, produced.Id.ToString());
        if (draw.Properties.FirstOrDefault(p => p.Name == Cx.ItProduced) is { } property) property.ReferenceItemTypeId = produced.ItemTypeId;   // its editor lists these
      }
      SetStatus(draw, AItemType.DrawAccepted, request.CommandId);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([draw.Id]), cancellationToken);
      var pattern = await context.Items.AsNoTracking().SingleAsync(i => i.Id == draw.ParentId, cancellationToken);
      return Describe(pattern, draw, "It is accepted.");
    }

    private static string Next => $"Work with these values. Then use {CmdExts.CmdAcceptDraw} with what you made, or {CmdExts.CmdRejectDraw} to get other ones.";

    private async Task<(Item Pattern, Item Draw)> Draw(int patternId, int todoId, string addedBy, int commandId, CancellationToken cancellationToken) {
      await context.LockRow(patternId, cancellationToken);         // or two draws at once would count the same option once
      var pattern = await context.LoadPart(patternId, AItemType.PatternModel, cancellationToken);
      var dimensions = await context.SurveyParts(pattern.Id, AItemType.PatternDimensionModel, cancellationToken);
      var options = await context.Items.Include(i => i.Properties)
        .Where(i => i.Parent!.ParentId == pattern.Id && !i.Parent.IsArchived && i.ItemTypeId == (int)AItemType.PatternOptionModel && !i.IsArchived)
        .OrderBy(i => i.Rank).ThenBy(i => i.Id).ToListAsync(cancellationToken);

      // All of it before anything is saved. Dimensions can be renamed, so their names are checked again.
      if (dimensions.Count == 0) throw new InvalidOperationException($"{pattern.Name} has no dimensions yet. Add them with {CmdExts.CmdAddPatDimension}.");
      var picks = new List<(Item Dimension, Item Option)>();
      foreach (var dimension in dimensions) {
        if (PatternExt.NameProblem(dimension.Name, picks.Select(p => p.Dimension.Name)) is { } problem) throw new InvalidOperationException(problem);
        var own = options.Where(o => o.ParentId == dimension.Id).ToList();
        if (own.Count == 0) throw new InvalidOperationException($"Dimension {dimension.Name} ({dimension.Id}) has no options. Add them with {CmdExts.CmdAddPatDimOption}.");
        var least = own.Min(o => o.PropInt(Cx.ItIssuedCount));
        var tier = own.Where(o => o.PropInt(Cx.ItIssuedCount) == least).ToList();
        picks.Add((dimension, tier[Random.Shared.Next(tier.Count)]));
      }

      var number = await context.Items.CountAsync(i => i.ParentId == pattern.Id && i.ItemTypeId == (int)AItemType.PatternDrawModel, cancellationToken) + 1;
      var draw = await context.AddItemRow(pattern.Id, pattern.MachineId, AItemType.PatternDrawModel, $"Draw {number}", cancellationToken);
      draw.SetProp(Cx.ItTodoItem, todoId.ToString());
      draw.SetProp(Cx.ItAddedBy, addedBy);
      foreach (var (index, (dimension, option)) in picks.Index()) {
        context.ItemProperties.Add(new ItemProperty(draw.Id, dimension.Name, option.Name, (int)ADataType.String, null, (int)AEditorType.String, FirstRank + index));
        option.SetProp(Cx.ItIssuedCount, (option.PropInt(Cx.ItIssuedCount) + 1).ToString());
      }
      context.AddChange(draw.Id, session.SessionId, commandId, ChangeLogExt.Added, null, "");
      return (pattern, draw);
    }

    private async Task<Item> LoadUndecided(int drawId, CancellationToken cancellationToken) {
      await context.LockRow(drawId, cancellationToken);            // a call that is sent twice finds it decided
      var draw = await context.LoadPart(drawId, AItemType.PatternDrawModel, cancellationToken);
      var status = (AItemType)draw.PropInt(Cx.ItDrawStatus);
      if (status is not (AItemType.DrawAccepted or AItemType.DrawRejected)) return draw;
      var replacedBy = draw.PropInt(Cx.ItReplacedBy);
      throw new InvalidOperationException($"{draw.Name} is already {(status == AItemType.DrawAccepted ? "accepted" : "rejected")}." +
        (replacedBy == 0 ? "" : $" Draw {replacedBy} replaced it."));
    }

    private void SetStatus(Item draw, AItemType status, int commandId) {
      context.AddChange(draw.Id, session.SessionId, commandId, Cx.ItDrawStatus, draw.Prop(Cx.ItDrawStatus), status.AsIntString());
      draw.SetProp(Cx.ItDrawStatus, status.AsIntString());
    }

    private Task<string> AddedBy(int todoId, CancellationToken cancellationToken) =>
      todoId == 0 ? Task.FromResult(session.Provider) : context.OperatorOf(todoId, session.Provider, cancellationToken);

    private static DrawDto Describe(Item pattern, Item draw, string message) =>
      new(draw.Id, draw.Name, pattern.Id, pattern.Name, ((AItemType)draw.PropInt(Cx.ItDrawStatus)).ToString().Replace("Draw", ""),
        draw.Properties.Where(p => p.ItemPropertyDefaultId == null).OrderBy(p => p.Rank).ToDictionary(p => p.Name, p => p.Value ?? ""), message);
  }
}
