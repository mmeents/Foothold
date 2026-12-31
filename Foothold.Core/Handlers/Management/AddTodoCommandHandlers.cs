using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Handlers.Todos;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Management {

  /// <summary>Puts a todo on a desk. It is never ready, so a running line can't take it before it is finished.</summary>
  /// <param name="Prompt">What to do, as plain text. Empty leaves it at the name.</param>
  /// <param name="RefItemId">The item that it is about, or 0.</param>
  /// <param name="FromTodoId">The todo that the agent checked in with, or 0.</param>
  public record AddTodoCommand(int DeskId, string Name, string? Prompt, int RefItemId = 0, int FromTodoId = 0, int CommandId = ChangeLogExt.FromApp)
    : IMcpRequest, IRequest<ManagementItemDto>;

  /// <summary>
  /// Says that a todo may be started. That is the owner's word, and who may give it is decided by the desk's role. It
  /// only works on a desk that is enabled, the same rule as for todos that are sent on. A desk that isn't can be a
  /// standing pass with many tools, and an agent could use this to let itself in there.
  /// </summary>
  public record SetTodoReadyCommand(int TodoId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<ManagementItemDto>;

  public class AddTodoCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<AddTodoCommand, ManagementItemDto>, IRequestHandler<SetTodoReadyCommand, ManagementItemDto> {

    public async Task<ManagementItemDto> Handle(AddTodoCommand request, CancellationToken cancellationToken) {
      var name = string.IsNullOrWhiteSpace(request.Name) ? throw new ArgumentException("Give it a name.") : request.Name.AsItemName();
      var desk = await context.LoadParent(request.DeskId, AItemType.DeskModel, AItemType.TodoModel, cancellationToken);
      var about = request.RefItemId == 0 ? null : await Find(request.RefItemId, cancellationToken)
        ?? throw new InvalidOperationException($"The item that it is about, {request.RefItemId}, was not found. Give 0 if there is none.");
      var from = request.FromTodoId == 0 ? null : await Find(request.FromTodoId, cancellationToken);

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var todo = await context.AddItemRow(desk.Id, desk.MachineId, AItemType.TodoModel, name, cancellationToken);
      todo.SetProp(Cx.ItUserPromptTemplate, AsTemplate(request.Prompt));
      if (about != null) {
        todo.SetProp(Cx.ItReferenceItem, about.Id.ToString());
        if (todo.Properties.FirstOrDefault(p => p.Name == Cx.ItReferenceItem) is { } property) property.ReferenceItemTypeId = about.ItemTypeId;
      }
      if (from != null) {
        todo.SetProp(Cx.ItFromTodo, from.Id.ToString());
        todo.SetProp(Cx.ItTodoDepth, (Math.Max(from.PropInt(Cx.ItTodoDepth), 0) + 1).ToString());
      }
      context.AddChange(todo.Id, session.SessionId, request.CommandId, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([desk.Id]), cancellationToken);
      return new ManagementItemDto(todo.Id, desk.Id, todo.Name, desk.Prop(Cx.ItEnabled).AsBoolean()
        ? $"It waits until it is marked ready, with {CmdExts.CmdSetTodoReady} or by the owner."
        : $"It waits until the owner marks it ready, because {desk.Name} is not enabled.");
    }

    public async Task<ManagementItemDto> Handle(SetTodoReadyCommand request, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockRow(request.TodoId, cancellationToken);
      var todo = await context.LoadPart(request.TodoId, AItemType.TodoModel, cancellationToken);
      var desk = await context.LoadParent(todo.ParentId ?? 0, AItemType.DeskModel, AItemType.TodoModel, cancellationToken);
      if (todo.Status() != AItemType.TodoNotStarted) throw new InvalidOperationException($"Todo {todo.Id} was started already: {todo.Status()}.");
      if (!desk.Prop(Cx.ItEnabled).AsBoolean())
        throw new InvalidOperationException($"{desk.Name} is not enabled, so only the owner can mark its todos ready, in the app.");

      var before = todo.Prop(Cx.ItConfirmedReady);
      if (before.AsBoolean()) return new ManagementItemDto(todo.Id, desk.Id, todo.Name, "It was ready already.");
      context.AddChange(todo.Id, session.SessionId, request.CommandId, Cx.ItConfirmedReady, before, true.ToString());
      todo.SetProp(Cx.ItConfirmedReady, true.ToString());
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([desk.Id, todo.Id]), cancellationToken);
      return new ManagementItemDto(todo.Id, desk.Id, todo.Name, "It is ready, and can be started now.");
    }

    private Task<Item?> Find(int itemId, CancellationToken cancellationToken) =>
      context.Items.AsNoTracking().Include(i => i.Properties).FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken);

    // The property is a template, and a request about code can have {{ in it. Only then does it need the marks that say so.
    private static string AsTemplate(string? prompt) {
      var text = (prompt ?? "").AsMemo();
      return text.Contains("{{") || text.Contains("{%") ? CloseTodoHandler.Literal(text) : text;
    }
  }
}
