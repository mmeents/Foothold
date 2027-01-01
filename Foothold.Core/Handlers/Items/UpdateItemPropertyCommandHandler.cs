using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Gateways;
using Foothold.Core.Handlers.ItemTypes;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Foothold.Core.Handlers.Items {

  /// <summary>
  /// Sets a property by name. The value goes through the same rules as the app's editor for it, so a lookup only
  /// takes what its list offers. Passwords are refused, and so is what only the owner or another tool should set.
  /// </summary>
  /// <param name="Value">Empty clears it. MCPSharp can't tell that from forgotten, so the result says so.</param>
  public record UpdateItemPropertyCommand(int ItemId, string? Name, string? Value) : IMcpRequest, IRequest<UpdatedPropertyDto>;

  public class UpdateItemPropertyCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<UpdateItemPropertyCommand, UpdatedPropertyDto> {

    private const int MaxListed = 25;

    private sealed record Found(int Id, string Name, int? EditorTypeId, int? DataTypeId, int? ReferenceItemTypeId, bool IsSecret);

    public async Task<UpdatedPropertyDto> Handle(UpdateItemPropertyCommand request, CancellationToken cancellationToken) {
      const int password = (int)AEditorType.Password;
      var type = await context.Items.Where(i => i.Id == request.ItemId && !i.IsArchived)
        .Select(i => (int?)i.ItemTypeId).FirstOrDefaultAsync(cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.ItemId} was not found.");
      var properties = await context.ItemProperties.AsNoTracking()
        .Where(p => p.ItemId == request.ItemId)
        .OrderBy(p => p.Rank).ThenBy(p => p.Id)
        .Select(p => new Found(p.Id, p.Name, p.EditorTypeId, p.ValueDataTypeId, p.ReferenceItemTypeId,
          p.EditorTypeId == password || (p.ItemPropertyDefault != null && p.ItemPropertyDefault.EditorTypeId == password)))
        .ToListAsync(cancellationToken);

      var name = request.Name?.Trim() ?? "";
      var property = properties.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException(properties.Count == 0
          ? $"Item {request.ItemId} has no properties."
          : $"There is no property named '{name}'. This item has: {string.Join(", ", properties.Select(p => p.Name))}.");
      if (property.IsSecret) throw new InvalidOperationException($"'{property.Name}' is a secret. Only the owner can set it, in the app.");

      var (value, referenceTypeId) = await Check(request.ItemId, property, request.Value ?? "", cancellationToken);
      CheckLocked((AItemType)type, property.Name, value);
      await CheckGateway(request.ItemId, (AItemType)type, property.Name, value, cancellationToken);
      await CheckSurvey(request.ItemId, (AItemType)type, cancellationToken);
      await context.SavePropertyRow(property.Id, session.SessionId, (int)ACmd.CmdUpdateItemProperty, value, referenceTypeId, cancellationToken);
      var note = await mediator.Send(new AfterPropertySaveCommand(request.ItemId, [property.Name], (int)ACmd.CmdUpdateItemProperty), cancellationToken);
      return new UpdatedPropertyDto(request.ItemId, property.Name, value, note ?? (value.Length == 0 ? "The property is now empty." : null));
    }

    // Properties that say what an agent may do, or that other tools keep in step.
    private static void CheckLocked(AItemType type, string name, string value) {
      var problem = (type, name) switch {
        (AItemType.DeskRoleModel, Cx.ItRoleCommands) or (AItemType.DeskModel, Cx.ItDeskRole) =>
          "It decides which tools an agent gets. Only the owner can set it, in the app.",
        (AItemType.PresModelClaudeModel, Cx.ItSkipPermissions) =>
          "It decides what Claude may do without asking. Only the owner can set it, in the app.",
        (AItemType.DeskModel, Cx.ItCurrentTodo) =>
          $"It is kept by {CmdExts.CmdCheckIn} and by the tools that close a todo.",
        (AItemType.TodoModel, Cx.ItConfirmedReady) when value.AsBoolean() =>       // or it could check in to any desk
          $"It says that a todo may be started. If you have {CmdExts.CmdSetTodoReady} use that, or else leave it to the owner.",
        (AItemType.TodoModel, Cx.ItStatus) =>                                      // in progress would get around Ready
          $"A todo is started with {CmdExts.CmdCheckIn}. To close it use {CmdExts.CmdCompleteTodo}, {CmdExts.CmdRejectTodo}, " +
          $"{CmdExts.CmdReviewPass} or {CmdExts.CmdReviewFail}: they also free its desk and send the work on.",
        (AItemType.TestSuiteModel, _) =>                                           // or it could leave out what fails
          "It decides what a test run covers. Only the owner can set it, in the app.",
        (AItemType.TestResultModel, _) =>
          $"It is what a test run found. For a new result use {CmdExts.CmdRunTests}.",
        (AItemType.GithubRepoModel, _) =>                                          // or it could have the token sent elsewhere
          "It is read from git, or says where a credential is sent. Only the owner can set it, in the app.",
        (AItemType.GithubRepoBranchModel, _) => "It is read from git.",
        (AItemType.SurveyModel, Cx.ItStatus) =>                                    // they check it, and end what isn't finished
          $"Use {CmdExts.CmdOpenSurvey} or {CmdExts.CmdCloseSurvey}.",
        (AItemType.SubmissionModel, _) or (AItemType.ResponseModel, _) =>          // or it could change what others said
          $"It is what somebody answered. To take a survey use {CmdExts.CmdAddSubmission}.",
        (AItemType.PatternDrawModel, not (Cx.ItDrawStatus or Cx.ItProduced)) =>    // or it could pick what it likes
          $"It is what was drawn. To get other values use {CmdExts.CmdRejectDraw}.",
        (AItemType.PatternOptionModel, Cx.ItIssuedCount) => $"It is kept by {CmdExts.CmdGetNextDraw}.",
        (AItemType.PdfModel, Cx.ItSourceDoc or Cx.ItPageCount or Cx.ItSha256) or (AItemType.PdfPageModel, not Cx.ItNotes) =>
          "It is read from the pdf.",
        _ => null
      };
      if (problem != null) throw new InvalidOperationException($"'{name}' can't be set to that here. {problem}");
    }

    // Once a survey is open, its questions and options stay what they were when people answered them.
    private async Task CheckSurvey(int itemId, AItemType type, CancellationToken cancellationToken) {
      if (type is not (AItemType.QuestionModel or AItemType.OptionModel)) return;
      var parents = context.Items.Where(i => i.Id == itemId).Select(i => type == AItemType.QuestionModel ? i.ParentId : i.Parent!.ParentId);
      var draft = AItemType.SurveyDraftState.AsIntString();
      if (await context.ItemProperties.AnyAsync(p => parents.Contains(p.ItemId) && p.Name == Cx.ItStatus && p.Value != draft, cancellationToken))
        throw new InvalidOperationException("The survey is not a draft any more. Changing it now would mix answers to different questions.");
    }

    // Two properties do more than hold a value: one archives, which is the owner's, and one says where a secret is sent.
    private async Task CheckGateway(int itemId, AItemType type, string name, string value, CancellationToken cancellationToken) {
      if (type == AItemType.GatewaysModel && !value.AsBoolean() && GatewayKind.All.Any(k => k.Switch == name))
        throw new InvalidOperationException("Turning a gateway off archives it and its models. Only the owner can do that, in the app.");
      if (type == AItemType.PresenceLmStudioGatewayModel && name == Cx.ItUrlBase
          && await context.ItemProperties.AnyAsync(p => p.ItemId == itemId && p.Name == Cx.ItApiToken && p.Value != null && p.Value != "", cancellationToken))
        throw new InvalidOperationException($"The gateway's {Cx.ItApiToken} is sent to this address. Only the owner can change it, in the app.");
    }

    private async Task<(string Value, int? ReferenceTypeId)> Check(int itemId, Found property, string value, CancellationToken cancellationToken) {
      var trimmed = value.Trim();
      if (trimmed.Length == 0) return ("", property.ReferenceItemTypeId);

      switch ((AEditorType)(property.EditorTypeId ?? (int)AEditorType.String)) {
        case AEditorType.Boolean:
          var isTrue = trimmed == "1" || trimmed.Equals("true", StringComparison.OrdinalIgnoreCase);
          if (!isTrue && trimmed != "0" && !trimmed.Equals("false", StringComparison.OrdinalIgnoreCase)) throw Wrong("true or false");
          return (isTrue.ToString(), property.ReferenceItemTypeId);

        case AEditorType.Integer or AEditorType.Decimal:
          if (property.DataTypeId == (int)ADataType.Decimal || property.EditorTypeId == (int)AEditorType.Decimal) {
            if (!decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)) throw Wrong("a number");
            return (number.ToString(CultureInfo.InvariantCulture), property.ReferenceItemTypeId);
          }
          if (!long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole)
              || (property.DataTypeId == (int)ADataType.Int && whole != (int)whole)) throw Wrong("a whole number");
          return (whole.ToString(CultureInfo.InvariantCulture), property.ReferenceItemTypeId);

        case AEditorType.Date:
          if (!DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, out _)) throw Wrong("a date, such as 2026-12-31");
          return (trimmed, property.ReferenceItemTypeId);

        case AEditorType.LookupType when trimmed != "0":           // 0 is how some defaults say none
          await CheckListed(itemId, property, [trimmed], cancellationToken);
          return (trimmed, property.ReferenceItemTypeId);

        case AEditorType.CmdPicker:
          var ids = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToArray();
          await CheckListed(itemId, property, ids, cancellationToken);
          return (string.Join(",", ids), property.ReferenceItemTypeId);

        case AEditorType.Reference when trimmed != "0":
          var id = int.TryParse(trimmed, out var parsed) ? parsed : throw Wrong("an item id");
          var typeId = await context.Items.Where(i => i.Id == id && !i.IsArchived)
            .Select(i => (int?)i.ItemTypeId).FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"'{property.Name}' refers to an item, and item {id} was not found.");
          return (id.ToString(), typeId);                          // the editor lists the items of this type

        default:
          return (TextFileWriter.ToLf(value).Replace("\n", Environment.NewLine), property.ReferenceItemTypeId);   // text boxes need \r\n
      }

      ArgumentException Wrong(string expected) => new($"'{property.Name}' takes {expected}, not '{PageBudget.Cut(trimmed, 100)}'.");
    }

    // The same query that fills the app's list.
    private async Task CheckListed(int itemId, Found property, string[] values, CancellationToken cancellationToken) {
      var options = property.ReferenceItemTypeId is not (null or 0)
        ? (await mediator.Send(new GetItemsByItemTypeQuery(property.ReferenceItemTypeId.Value, itemId), cancellationToken)).ToList()
        : [];
      var allowed = options.Select(o => Convert.ToString(o.Value, CultureInfo.InvariantCulture)).ToHashSet();
      var wrong = values.FirstOrDefault(v => !allowed.Contains(v));
      if (wrong == null) return;
      var list = string.Join(", ", options.Take(MaxListed).Select(o => $"{o.Value} {o.DisplayText}"));
      throw new ArgumentException($"'{wrong}' is not a choice for '{property.Name}'. " +
        (options.Count == 0 ? "There is nothing to choose from yet." : $"Give the id of one of: {list}{(options.Count > MaxListed ? ", ..." : "")}."));
    }
  }
}
