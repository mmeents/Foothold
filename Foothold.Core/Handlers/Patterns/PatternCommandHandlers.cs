using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Foothold.Core.Handlers.Patterns {

  // A pattern has dimensions, and each of those has options. A draw takes one option of every dimension, so that work
  // done from one pattern comes out different every time. CommandId is an ACmd, or FromApp.

  /// <summary>Adds a pattern to the organization, a project folder or a folder inside one.</summary>
  public record AddPatternCommand(int FolderId, string Name, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<PatternPartDto>;

  /// <param name="Options">Separated by commas or lines. One in double quotes can have commas in it. May be empty.</param>
  public record AddPatDimensionCommand(int PatternId, string Name, string? Options, int CommandId = ChangeLogExt.FromApp)
    : IMcpRequest, IRequest<PatternPartDto>;

  public record AddPatDimOptionCommand(int DimensionId, string Option, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<PatternPartDto>;

  /// <param name="Id">Of the pattern, dimension or option that was added.</param>
  /// <param name="Options">Of the dimension, now.</param>
  public record PatternPartDto(int Id, int ParentId, string Name, IReadOnlyList<string>? Options, string Note);

  public class PatternCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<AddPatternCommand, PatternPartDto>, IRequestHandler<AddPatDimensionCommand, PatternPartDto>,
      IRequestHandler<AddPatDimOptionCommand, PatternPartDto> {

    public async Task<PatternPartDto> Handle(AddPatternCommand request, CancellationToken cancellationToken) {
      var name = Needed(request.Name, "name");
      var folder = await context.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == request.FolderId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.FolderId} was not found.");
      if ((AItemType)folder.ItemTypeId is not (AItemType.OrganizationModel or AItemType.ProjectFolderModel or AItemType.RelativeFolderModel))
        throw new InvalidOperationException("A pattern goes in the organization, a project folder or a folder inside one.");

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var pattern = await Add(folder, AItemType.PatternModel, name, request.CommandId, cancellationToken);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([folder.Id]), cancellationToken);
      return new PatternPartDto(pattern.Id, folder.Id, pattern.Name, null,
        $"Add its dimensions with {CmdExts.CmdAddPatDimension}. Then {CmdExts.CmdGetNextDraw} takes one option of each.");
    }

    public async Task<PatternPartDto> Handle(AddPatDimensionCommand request, CancellationToken cancellationToken) {
      var name = Needed(request.Name, "name");
      var options = SplitOptions(request.Options);

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockRow(request.PatternId, cancellationToken);
      var pattern = await context.LoadPart(request.PatternId, AItemType.PatternModel, cancellationToken);
      var others = await context.Items.Where(i => i.ParentId == pattern.Id && i.ItemTypeId == (int)AItemType.PatternDimensionModel && !i.IsArchived)
        .Select(i => i.Name).ToListAsync(cancellationToken);
      if (PatternExt.NameProblem(name, others) is { } problem) throw new ArgumentException(problem);

      var dimension = await Add(pattern, AItemType.PatternDimensionModel, name, request.CommandId, cancellationToken);
      foreach (var option in options) await Add(dimension, AItemType.PatternOptionModel, option, request.CommandId, cancellationToken);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([pattern.Id]), cancellationToken);
      return new PatternPartDto(dimension.Id, pattern.Id, dimension.Name, options,
        options.Count == 0 ? $"It has no options yet. Add them with {CmdExts.CmdAddPatDimOption}." : $"It has {options.Count} options.");
    }

    public async Task<PatternPartDto> Handle(AddPatDimOptionCommand request, CancellationToken cancellationToken) {
      var name = Needed(request.Option, "name");
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var dimension = await context.LoadPart(request.DimensionId, AItemType.PatternDimensionModel, cancellationToken);
      await context.LockRow(dimension.ParentId ?? 0, cancellationToken);           // or a draw could change the counts meanwhile
      var others = await context.Items.AsNoTracking().Include(i => i.Properties)
        .Where(i => i.ParentId == dimension.Id && i.ItemTypeId == (int)AItemType.PatternOptionModel && !i.IsArchived)
        .OrderBy(i => i.Rank).ThenBy(i => i.Id).ToListAsync(cancellationToken);
      if (others.Any(o => o.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException($"{dimension.Name} already has the option {name}.");

      var option = await Add(dimension, AItemType.PatternOptionModel, name, request.CommandId, cancellationToken);
      // Joins in at the level of the others. From 0 it would come up at every draw until it had caught up.
      var level = others.Select(o => o.PropInt(Cx.ItIssuedCount)).DefaultIfEmpty().Min();
      if (level > 0) option.SetProp(Cx.ItIssuedCount, level.ToString());
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([dimension.Id]), cancellationToken);
      return new PatternPartDto(option.Id, dimension.Id, option.Name, [.. others.Select(o => o.Name), option.Name], $"{dimension.Name} has {others.Count + 1} options now.");
    }

    // The caller has the transaction, and saves.
    private async Task<Item> Add(Item parent, AItemType type, string name, int commandId, CancellationToken cancellationToken) {
      var row = await context.AddItemRow(parent.Id, parent.MachineId, type, name, cancellationToken);
      context.AddChange(row.Id, session.SessionId, commandId, ChangeLogExt.Added, null, "");
      return row;
    }

    private static string Needed(string? text, string what) =>
      string.IsNullOrWhiteSpace(text) ? throw new ArgumentException($"Give it a {what}.") : text.Trim();

    /// <summary>Without empty ones, and each only once.</summary>
    internal static List<string> SplitOptions(string? text) {
      var options = new List<string>();
      var option = new StringBuilder();
      var quoted = false;
      foreach (var c in (text ?? "") + ",") {
        if (c == '"') quoted = !quoted;
        else if (c is '\n' or '\r' || (c == ',' && !quoted)) {
          var name = option.ToString().Trim();
          if (name.Length > 0 && !options.Contains(name, StringComparer.OrdinalIgnoreCase)) options.Add(name);
          option.Clear();
          quoted = false;                                          // a quote that isn't closed ends with its line
        } else option.Append(c);
      }
      var rest = option.ToString().TrimEnd(',').Trim();            // after a quote that was never closed
      if (rest.Length > 0 && !options.Contains(rest, StringComparer.OrdinalIgnoreCase)) options.Add(rest);
      return options;
    }
  }

  internal static class PatternExt {
    private const int MaxNameLength = 100;                         // a draw keeps each dimension as a property

    private static readonly HashSet<string> OwnNames =
      new(ItemPropertyDefaultsExt.DefaultProps[AItemType.PatternDrawModel].Select(p => p.Key), StringComparer.OrdinalIgnoreCase);

    /// <summary>Why a dimension can't have this name, or null when it can.</summary>
    internal static string? NameProblem(string name, IEnumerable<string> others) =>
      name.Length > MaxNameLength ? $"The name of a dimension can have {MaxNameLength} characters."
      : OwnNames.Contains(name) ? $"A dimension can't be named {name}, because every draw has a property of its own with that name."
      : others.Contains(name, StringComparer.OrdinalIgnoreCase) ? $"There is already a dimension named {name}."
      : null;
  }
}
