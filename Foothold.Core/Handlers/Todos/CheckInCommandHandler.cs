using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Todos {

  /// <summary>
  /// How an agent starts: it says which todo it was given, and gets its instructions and the tools of the desk's role.
  /// Checking in again is fine, for example after a restart. Another todo takes the place of the one before.
  /// </summary>
  public record CheckInCommand(int TodoId) : IMcpRequest, IRequest<CheckedInDto>;

  /// <param name="Instructions">From the operator and the desk: how to work.</param>
  /// <param name="Request">From the todo: what to do.</param>
  /// <param name="RefItemId">The item that the todo is about.</param>
  /// <param name="Tools">What is unlocked until the todo is closed.</param>
  public record CheckedInDto(int TodoId, string Name, string Desk, string Instructions, string Request, int? RefItemId, IReadOnlyList<string> Tools);

  public class CheckInCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session, ToolGuard guard)
    : IRequestHandler<CheckInCommand, CheckedInDto> {

    public async Task<CheckedInDto> Handle(CheckInCommand request, CancellationToken cancellationToken) {
      // Before the claim, or a desk that isn't set up would be left with a todo nobody can work on.
      var desk = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Children.Any(c => c.Id == request.TodoId), cancellationToken);
      var tools = desk == null ? [] : await ToolGuard.ToolsOf(context, desk, cancellationToken);
      if (desk?.ItemTypeId == (int)AItemType.DeskModel && tools.Count == 0)
        throw new InvalidOperationException($"{desk.Name} has no {Cx.ItDeskRole} with {Cx.ItRoleCommands}, so there are no tools to unlock. The owner sets those in the app.");

      var todo = await context.ClaimTodo(request.TodoId, session.SessionId, (int)ACmd.CmdCheckIn, cancellationToken);
      guard.TodoId = todo.Id;
      await mediator.Publish(new ItemsChangedNotification([todo.ParentId!.Value]), cancellationToken);

      var operatorId = todo.Parent!.PropInt(Cx.ItOperator);
      var member = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == operatorId && !i.IsArchived, cancellationToken);
      var parts = new[] { member?.Prop(Cx.ItSystemPrompt), await mediator.RenderProp(todo.Parent!, Cx.ItSystemPromptTemplate, cancellationToken) };
      var prompt = await mediator.RenderProp(todo, Cx.ItUserPromptTemplate, cancellationToken);
      var refItemId = todo.PropInt(Cx.ItReferenceItem);
      return new CheckedInDto(todo.Id, todo.Name, todo.Parent!.Name,
        string.Join(Environment.NewLine, parts.Where(p => !string.IsNullOrWhiteSpace(p))),
        prompt.Length == 0 ? todo.Name : prompt, refItemId == 0 ? null : refItemId, tools.Select(t => t.McpCode()).ToList());
    }
  }
}
