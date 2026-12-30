using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Templates;
using Foothold.Core.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {

  /// <summary>What everything that starts a todo shares.</summary>
  public static class TodoRowExt {

    /// <summary>
    /// Makes a todo the one its desk is working on, and marks it in progress. Fine to call again for the same todo.
    /// One that isn't started has to be ready, because that is how the owner says it may be. Returns it with its desk
    /// and the properties of both.
    /// </summary>
    internal static async Task<Item> ClaimTodo(this FootholdDb context, int todoId, int sessionId, int commandId,
        CancellationToken cancellationToken) {

      var deskId = await context.Items.Where(i => i.Id == todoId && !i.IsArchived && i.ItemTypeId == (int)AItemType.TodoModel
          && i.Parent != null && !i.Parent.IsArchived && i.Parent.ItemTypeId == (int)AItemType.DeskModel)
        .Select(i => i.ParentId).FirstOrDefaultAsync(cancellationToken)
        ?? throw new InvalidOperationException($"There is no todo with id {todoId} on a desk.");

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      // Two todos of one desk can't both be claimed: the second waits here, and then finds the desk busy.
      await context.Items.FromSql($"SELECT * FROM Items WITH (UPDLOCK) WHERE Id = {deskId}").AsNoTracking().ToListAsync(cancellationToken);
      var todo = await context.Items.Include(i => i.Properties).Include(i => i.Parent!).ThenInclude(p => p.Properties)
        .SingleAsync(i => i.Id == todoId, cancellationToken);
      var desk = todo.Parent!;

      var status = (AItemType)todo.PropInt(Cx.ItStatus);
      if (!status.IsOpenTodo()) throw new InvalidOperationException($"Todo {todoId} is already closed: {status}.");
      if (status == AItemType.TodoNotStarted && !todo.Prop(Cx.ItConfirmedReady).AsBoolean())
        throw new InvalidOperationException($"Todo {todoId} is not marked {Cx.ItConfirmedReady} yet. The owner does that.");
      var current = desk.PropInt(Cx.ItCurrentTodo);
      if (current != todoId && await context.IsOpenTodo(current, cancellationToken))
        throw new InvalidOperationException($"{desk.Name} is still working on todo {current}.");

      var started = ((int)AItemType.TodoInProgress).ToString();
      context.AddChange(todoId, sessionId, commandId, Cx.ItStatus, todo.Prop(Cx.ItStatus), started);
      todo.SetProp(Cx.ItStatus, started);
      desk.SetProp(Cx.ItCurrentTodo, todoId.ToString());
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      return todo;
    }

    internal static bool IsOpenTodo(this AItemType status) => status is AItemType.TodoNotStarted or AItemType.TodoInProgress;

    // A desk can be left pointing at a todo that was closed or archived in the app. That one shouldn't block it.
    private static async Task<bool> IsOpenTodo(this FootholdDb context, int todoId, CancellationToken cancellationToken) {
      if (todoId == 0) return false;
      var status = await context.ItemProperties.Where(p => p.ItemId == todoId && !p.Item.IsArchived && p.Name == Cx.ItStatus)
        .Select(p => p.Value).FirstOrDefaultAsync(cancellationToken);
      return ((AItemType)status.AsInt32()).IsOpenTodo();
    }

    /// <summary>Who works on a todo: the model behind its desk. Without one it is the member, or else the fallback.</summary>
    internal static async Task<string> OperatorOf(this FootholdDb context, int todoId, string fallback, CancellationToken cancellationToken) {
      Task<Item?> Load(int itemId) => context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken);

      var desk = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Children.Any(c => c.Id == todoId && !c.IsArchived && c.ItemTypeId == (int)AItemType.TodoModel), cancellationToken)
        ?? throw new InvalidOperationException($"There is no todo with id {todoId} on a desk.");
      var member = await Load(desk.PropInt(Cx.ItOperator));
      var model = member == null ? null : await Load(member.PropInt(Cx.ItPresence));
      return new[] { model?.Prop(Cx.ItModelKey), model?.Name, member?.Name }.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? fallback;
    }

    /// <summary>What an operator is told: how to work, from itself and the desk, and what to do, from the todo.</summary>
    /// <param name="todo">With its desk, and the properties of both.</param>
    internal static async Task<(string Instructions, string Request)> BuildPrompts(this FootholdDb context, IMediator mediator, Item todo,
        CancellationToken cancellationToken) {

      var operatorId = todo.Parent!.PropInt(Cx.ItOperator);
      var member = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == operatorId && !i.IsArchived, cancellationToken);
      var parts = new[] { member?.Prop(Cx.ItSystemPrompt), await mediator.RenderProp(todo.Parent!, Cx.ItSystemPromptTemplate, cancellationToken) };
      var request = await mediator.RenderProp(todo, Cx.ItUserPromptTemplate, cancellationToken);
      return (string.Join(Environment.NewLine, parts.Where(p => !string.IsNullOrWhiteSpace(p))), request.Length == 0 ? todo.Name : request);
    }

    /// <summary>A template property of a loaded row, filled in. Empty when it has none.</summary>
    internal static async Task<string> RenderProp(this IMediator mediator, Item row, string name, CancellationToken cancellationToken = default) {
      var template = row.Properties.FirstOrDefault(p => p.Name == name);
      return string.IsNullOrWhiteSpace(template?.Value) ? "" : await mediator.Send(new RenderFieldTemplate(template.ToDto()), cancellationToken);
    }
  }
}
