using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;

namespace Foothold.Core.Handlers.Todos {

  /// <summary>The work is done: a new todo with the note goes to the desk's OnSuccessTo.</summary>
  /// <param name="ProducedItemId">What the next desk should work on. 0 keeps this todo's own RefItem.</param>
  public record CompleteTodoCommand(int TodoId, string? Note, int ProducedItemId = 0) : IClosesTodo, IMcpRequest, IRequest<ClosedTodoDto>;

  /// <summary>It can't be done as asked: a new todo with the reason goes to the desk's OnPushbackTo.</summary>
  public record RejectTodoCommand(int TodoId, string? Reason) : IClosesTodo, IMcpRequest, IRequest<ClosedTodoDto>;

  /// <summary>Like complete, but sends the original request along.</summary>
  public record ReviewPassCommand(int TodoId, string? Notes) : IClosesTodo, IMcpRequest, IRequest<ClosedTodoDto>;

  /// <summary>Like reject, but sends the original request along.</summary>
  public record ReviewFailCommand(int TodoId, string? Notes, string? ChangeRequest) : IClosesTodo, IMcpRequest, IRequest<ClosedTodoDto>;

  /// <summary>
  /// Gives up on a todo that no operator closed. For the line that runs them, so there is no tool for it. It always
  /// closes the todo and frees the desk, even when nothing can be sent on.
  /// </summary>
  public record FailTodoCommand(int TodoId, string Reason) : IMcpRequest, IRequest<ClosedTodoDto>;

  public class CompleteTodoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : CloseTodoHandler(context, mediator, session), IRequestHandler<CompleteTodoCommand, ClosedTodoDto> {

    public Task<ClosedTodoDto> Handle(CompleteTodoCommand request, CancellationToken cancellationToken) {
      var note = Required(request.Note, "Give a note: it is all the next desk hears about what you did.");
      return Close(new Closing(request.TodoId, (int)ACmd.CmdCompleteTodo, AItemType.TodoCompleteForward, Cx.ItOnSuccessSendTo, note) {
        ProducedItemId = request.ProducedItemId,
        Prompt = w => Task.FromResult(Lines(
          w.Produced == null ? null : $"Working on {Describe(w.Produced)} from previous todo id {w.Todo.Id}.",
          $"Previous todo notes given: {note}"))
      }, cancellationToken);
    }
  }

  public class RejectTodoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : CloseTodoHandler(context, mediator, session), IRequestHandler<RejectTodoCommand, ClosedTodoDto> {

    public Task<ClosedTodoDto> Handle(RejectTodoCommand request, CancellationToken cancellationToken) {
      var reason = Required(request.Reason, "Give the reason, or it can't be fixed.");
      return Close(new Closing(request.TodoId, (int)ACmd.CmdRejectTodo, AItemType.TodoAbortedPushBack, Cx.ItOnPushbackSendTo, reason) {
        NamePrefix = Rejected,
        Prompt = w => Task.FromResult(Lines(
          $"Rejected{(w.Reference == null ? "" : $" on {Describe(w.Reference)}")} from previous todo id {w.Todo.Id}.",
          $"Reason: {reason}"))
      }, cancellationToken);
    }
  }

  public class ReviewPassCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : CloseTodoHandler(context, mediator, session), IRequestHandler<ReviewPassCommand, ClosedTodoDto> {

    public Task<ClosedTodoDto> Handle(ReviewPassCommand request, CancellationToken cancellationToken) {
      var notes = string.IsNullOrWhiteSpace(request.Notes) ? "Passed." : request.Notes.Trim();
      return Close(new Closing(request.TodoId, (int)ACmd.CmdReviewPass, AItemType.TodoCompleteForward, Cx.ItOnSuccessSendTo, notes) {
        Prompt = async w => Lines($"Original request: {await OriginalRequest(w)}", $"Review notes: {notes}")
      }, cancellationToken);
    }
  }

  public class ReviewFailCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : CloseTodoHandler(context, mediator, session), IRequestHandler<ReviewFailCommand, ClosedTodoDto> {

    public Task<ClosedTodoDto> Handle(ReviewFailCommand request, CancellationToken cancellationToken) {
      var change = Required(request.ChangeRequest, "Give the change request: what has to change before it can pass.");
      var notes = request.Notes?.Trim() ?? "";
      var reason = Lines(notes, $"Change request: {change}");
      return Close(new Closing(request.TodoId, (int)ACmd.CmdReviewFail, AItemType.TodoAbortedPushBack, Cx.ItOnPushbackSendTo, reason) {
        Prompt = async w => Lines($"Original request: {await OriginalRequest(w)}",
          notes.Length == 0 ? null : $"Review notes: {notes}", $"Change request: {change}")
      }, cancellationToken);
    }
  }

  public class FailTodoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : CloseTodoHandler(context, mediator, session), IRequestHandler<FailTodoCommand, ClosedTodoDto> {

    public Task<ClosedTodoDto> Handle(FailTodoCommand request, CancellationToken cancellationToken) =>
      CloseAnyway(new Closing(request.TodoId, ChangeLogExt.FromApp, AItemType.TodoFailedForward, Cx.ItOnFailSendTo,
          $"Fail reason: {request.Reason}") {
        IsForced = true,
        Prompt = async w => Lines($"Original request: {await OriginalRequest(w)}", $"Fail details: {request.Reason}")
      }, cancellationToken);
  }
}
