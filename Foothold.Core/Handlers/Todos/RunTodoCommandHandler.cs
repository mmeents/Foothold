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
  /// Has a desk's operator work on a todo once, and waits for it. The operator only gets told to check in. The rest,
  /// such as its instructions and tools, it gets from that.
  /// </summary>
  /// <remarks>Cancelling stops the operator. The todo stays in progress, and is the first one when the line runs again.</remarks>
  public record RunTodoCommand(int TodoId) : IMcpRequest, IRequest<RunTodoResult>;

  /// <param name="Message">What the operator said, or what went wrong.</param>
  public record RunTodoResult(int TodoId, RunTodoOutcome Outcome, int? AttemptId, string Message);

  public enum RunTodoOutcome {
    /// <summary>The operator closed the todo.</summary>
    Closed,
    /// <summary>It ended without closing the todo, and may try again.</summary>
    TryAgain,
    /// <summary>It did that too often. The todo was failed, which sends it on.</summary>
    GaveUp,
    /// <summary>Nothing was started, because something isn't set up. Another todo may do better.</summary>
    NotStarted,
    /// <summary>The gateway gave an error. The next todo would probably get the same one, so the line should stop.</summary>
    GatewayFailed
  }

  public class RunTodoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session, IEnumerable<IGatewayService> services)
    : IRequestHandler<RunTodoCommand, RunTodoResult> {

    private sealed record Setup(Item Member, Item Model, Item Gateway);

    public async Task<RunTodoResult> Handle(RunTodoCommand request, CancellationToken cancellationToken) {
      Setup setup;
      Item todo;
      try {
        setup = await FindSetup(request.TodoId, cancellationToken);
        todo = await context.ClaimTodo(request.TodoId, session.SessionId, ChangeLogExt.FromApp, cancellationToken);
      } catch (InvalidOperationException ex) {
        return new RunTodoResult(request.TodoId, RunTodoOutcome.NotStarted, null, ex.Message);
      }

      var attempts = await context.Items.Include(i => i.Properties)
        .Where(i => i.ParentId == todo.Id && i.ItemTypeId == (int)AItemType.TodoAttemptModel).ToListAsync(cancellationToken);
      foreach (var left in attempts.Where(a => a.PropInt(Cx.ItStatus) == (int)AItemType.RunInProgress))
        EndAttempt(left, AItemType.RunFailed, "The app closed before this ended.");
      // Only the ones that ran to their end count. It isn't the operator's fault when a gateway is down or the line was stopped.
      var tries = attempts.Count(a => a.PropInt(Cx.ItStatus) == (int)AItemType.RanWithoutClose);
      var maxTries = Math.Max(todo.Parent!.PropInt(Cx.ItMaxAttempts), 1);
      if (tries >= maxTries) {                                               // the owner may have lowered it
        await context.SaveChangesAsync(cancellationToken);
        return await GiveUp(todo.Id, null, tries, cancellationToken);
      }

      var (instructions, prompt) = await context.BuildPrompts(mediator, todo, cancellationToken);
      var attempt = await context.AddItemRow(todo.Id, todo.MachineId, AItemType.TodoAttemptModel, $"Take {attempts.Count + 1}", cancellationToken);
      attempt.SetProp(Cx.ItOperator, setup.Member.Id.ToString());
      attempt.SetProp(Cx.ItSystemPrompt, instructions);
      attempt.SetProp(Cx.ItUserPrompt, prompt);
      await context.SaveChangesAsync(cancellationToken);
      await Changed(todo);

      string? answer = null, problem = null;
      try {
        var service = services.Single(s => (int)s.GatewayType == setup.Gateway.ItemTypeId);
        answer = await service.ChatAsync(setup.Gateway, setup.Model, Opening(todo.Id), cancellationToken);
      } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
        await SaveEnd(attempt.Id, AItemType.RunFailed, "The line was stopped.");
        await Changed(todo);
        throw;
      } catch (Exception ex) {
        problem = ex.Message;
      }

      // The operator works in another process, so what this one has loaded is old by now. What happened is saved whatever
      // the caller does meanwhile.
      context.ChangeTracker.Clear();
      var status = await context.ItemProperties.AsNoTracking().Where(p => p.ItemId == todo.Id && p.Name == Cx.ItStatus)
        .Select(p => p.Value).FirstOrDefaultAsync(CancellationToken.None);
      RunTodoResult result;
      if (!((AItemType)status.AsInt32()).IsOpenTodo()) {                     // also when the gateway failed after that
        await SaveEnd(attempt.Id, AItemType.RunCompleted, answer ?? problem ?? "");
        result = new RunTodoResult(todo.Id, RunTodoOutcome.Closed, attempt.Id, answer ?? problem ?? "");
      } else if (problem != null) {
        await SaveEnd(attempt.Id, AItemType.RunFailed, problem);
        result = new RunTodoResult(todo.Id, RunTodoOutcome.GatewayFailed, attempt.Id, problem);
      } else if (tries + 1 >= maxTries) {
        result = await GiveUp(todo.Id, attempt.Id, tries + 1, CancellationToken.None);     // before its end, so it gets the link to the next todo
        await SaveEnd(attempt.Id, AItemType.RanWithoutClose, answer ?? "");
      } else {
        await SaveEnd(attempt.Id, AItemType.RanWithoutClose, answer ?? "");
        result = new RunTodoResult(todo.Id, RunTodoOutcome.TryAgain, attempt.Id, answer ?? "");
      }
      await Changed(todo);
      return result;
    }

    /// <summary>All that the operator is told. It names the tools, because small models don't look for them.</summary>
    public static string Opening(int todoId) =>
      $"You have been given todo {todoId}. Call the {ACmd.CmdCheckIn.McpCode()} tool of {Cx.McpServerName} with todoId {todoId}. " +
      "It returns your instructions and unlocks your tools. Follow the instructions, and when you are done close the todo with one of " +
      $"those tools, such as {ACmd.CmdCompleteTodo.McpCode()}. The work only counts when the todo is closed.";

    /// <summary>From the todo to the gateway, or why there is no way.</summary>
    private async Task<Setup> FindSetup(int todoId, CancellationToken cancellationToken) {
      var desk = (await Load(todoId, cancellationToken))?.Parent;
      if (desk?.ItemTypeId != (int)AItemType.DeskModel) throw new InvalidOperationException($"There is no todo with id {todoId} on a desk.");
      if (!desk.Prop(Cx.ItEnabled).AsBoolean()) throw new InvalidOperationException($"{desk.Name} is not enabled.");
      if ((await ToolGuard.ToolsOf(context, desk, cancellationToken)).Count == 0)
        throw new InvalidOperationException($"{desk.Name} has no {Cx.ItDeskRole} with {Cx.ItRoleCommands}.");

      var member = await Load(desk.PropInt(Cx.ItOperator), cancellationToken);
      if (member?.ItemTypeId != (int)AItemType.TeamMemberModel) throw new InvalidOperationException($"{desk.Name} has no {Cx.ItOperator}.");
      var model = await Load(member.PropInt(Cx.ItPresence), cancellationToken)
        ?? throw new InvalidOperationException($"{member.Name} has no {Cx.ItPresence}, or that model is gone.");
      if (model.Parent is not { IsArchived: false } gateway || GatewayKind.Of(gateway.ItemTypeId) == null)
        throw new InvalidOperationException($"{member.Name} is {model.Name}, which no line can run.");
      if (gateway.MachineId != session.MachineId) throw new InvalidOperationException($"{gateway.Name} is on another machine.");
      if (model.Prop(Cx.ItModelKey).Length == 0) throw new InvalidOperationException($"{model.Name} has no {Cx.ItModelKey}.");
      return new Setup(member, model, gateway);
    }

    private Task<Item?> Load(int itemId, CancellationToken cancellationToken) =>
      context.Items.AsNoTracking().Include(i => i.Properties).Include(i => i.Parent!).ThenInclude(p => p.Properties)
        .FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken);

    private async Task<RunTodoResult> GiveUp(int todoId, int? attemptId, int tries, CancellationToken cancellationToken) {
      var closed = await mediator.Send(new FailTodoCommand(todoId, $"The operator ended {tries} times without closing the todo."), cancellationToken);
      var next = closed.NextTodoId == null ? "Nothing was sent on." : $"Todo {closed.NextTodoId} went to {closed.NextDesk}.";
      return new RunTodoResult(todoId, RunTodoOutcome.GaveUp, attemptId, $"Not closed after {tries} tries. {next}");
    }

    private async Task SaveEnd(int attemptId, AItemType status, string response) {
      context.ChangeTracker.Clear();
      var attempt = await context.Items.Include(i => i.Properties).SingleAsync(i => i.Id == attemptId);
      EndAttempt(attempt, status, response);
      await context.SaveChangesAsync();
    }

    private static void EndAttempt(Item attempt, AItemType status, string response) {
      attempt.SetProp(Cx.ItStatus, ((int)status).ToString());
      attempt.SetProp(Cx.ItResponse, response);
    }

    private Task Changed(Item todo) => mediator.Publish(new ItemsChangedNotification([todo.ParentId!.Value, todo.Id]));
  }
}
