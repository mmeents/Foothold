using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Templates;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Todos {

  /// <param name="NextTodoId">The todo that carries on from here. Null when there was nowhere to send one.</param>
  /// <param name="Note">Something the owner may have to do, or null.</param>
  public record ClosedTodoDto(int TodoId, string Status, int? NextTodoId, string? NextDesk, string? Note);

  /// <summary>
  /// What all the ways to close a todo share: it gets its status and reason, its desk is free again, and a new todo
  /// goes to another desk. All in one transaction, so a todo is never closed with its successor missing or half made.
  /// </summary>
  public abstract class CloseTodoHandler(FootholdDb context, IMediator mediator, IAppSessionService session) {
    private const string FromId = " fromId:";
    private protected const string Rejected = "Rejected: ";

    /// <param name="SendTo">The desk's property that names the next desk. Null sends nothing on.</param>
    private protected sealed record Closing(int TodoId, int CommandId, AItemType Status, string? SendTo, string Reason) {
      public int ProducedItemId { get; init; }
      public string NamePrefix { get; init; } = "";
      /// <summary>Closes it whatever its desk is working on, and doesn't mark the new todo ready: the owner should look first.</summary>
      public bool IsForced { get; init; }
      /// <summary>The new todo's instructions, as plain text.</summary>
      public required Func<Working, Task<string>> Prompt { get; init; }
    }

    /// <param name="Reference">What was produced, or else what the todo was about.</param>
    /// <param name="Attempt">The run that is going on, if a line started one.</param>
    private protected sealed record Working(Item Todo, Item? Produced, Item? Reference, Item? Attempt);

    private protected async Task<ClosedTodoDto> Close(Closing closing, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      // A second call waits here, and then finds the todo closed.
      await context.Items.FromSql($"SELECT * FROM Items WITH (UPDLOCK) WHERE Id = {closing.TodoId}").AsNoTracking().ToListAsync(cancellationToken);
      var todo = await context.Items.Include(i => i.Properties).Include(i => i.Parent!).ThenInclude(p => p.Properties)
        .FirstOrDefaultAsync(i => i.Id == closing.TodoId && !i.IsArchived && i.ItemTypeId == (int)AItemType.TodoModel, cancellationToken)
        ?? throw new InvalidOperationException($"There is no todo with id {closing.TodoId}.");
      var desk = todo.Parent;

      var status = (AItemType)todo.PropInt(Cx.ItStatus);
      if (status is not (AItemType.TodoNotStarted or AItemType.TodoInProgress)) {
        if (!closing.IsForced) throw new InvalidOperationException($"Todo {todo.Id} is already closed: {status}.");
        AddReason(todo, closing);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ClosedTodoDto(todo.Id, status.ToString(), null, null, "It was closed already. Only the reason was added.");
      }
      var current = desk?.PropInt(Cx.ItCurrentTodo) ?? 0;
      if (!closing.IsForced && current != todo.Id)
        throw new InvalidOperationException($"Todo {todo.Id} is not what its desk is working on. " +
          (current == 0 ? "The desk has no current todo." : $"That is todo {current}."));

      var produced = closing.ProducedItemId == 0 ? null : await Find(closing.ProducedItemId, cancellationToken)
        ?? throw new InvalidOperationException($"The produced item {closing.ProducedItemId} was not found. Give 0 if there is none.");
      var reference = produced ?? await Find(todo.PropInt(Cx.ItReferenceItem), cancellationToken);
      var attempt = (await context.Items.Include(i => i.Properties)
        .Where(i => i.ParentId == todo.Id && i.ItemTypeId == (int)AItemType.TodoAttemptModel && !i.IsArchived)
        .OrderByDescending(i => i.Id).ToListAsync(cancellationToken))
        .FirstOrDefault(a => a.PropInt(Cx.ItStatus) == (int)AItemType.RunInProgress);

      var (target, note) = await FindTarget(desk, todo, closing.SendTo, cancellationToken);
      Item? next = null;
      if (target != null) {
        var prompt = await closing.Prompt(new Working(todo, produced, reference, attempt));
        next = await AddNext(todo, target, closing, produced, reference, prompt, cancellationToken);
        attempt?.SetProp(Cx.ItContinueTodo, next.Id.ToString());
        if (!closing.IsForced) {
          if (target.Prop(Cx.ItEnabled).AsBoolean()) next.SetProp(Cx.ItConfirmedReady, true.ToString());
          else note = $"{note} Todo {next.Id} waits until the owner marks it ready, because {target.Name} is not enabled.".Trim();
        }
      }

      AddReason(todo, closing);
      var newStatus = ((int)closing.Status).ToString();
      context.AddChange(todo.Id, session.SessionId, closing.CommandId, Cx.ItStatus, todo.Prop(Cx.ItStatus), newStatus);
      todo.SetProp(Cx.ItStatus, newStatus);
      if (current == todo.Id) desk!.SetProp(Cx.ItCurrentTodo, "");
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);

      var changed = new[] { desk?.Id, target?.Id }.OfType<int>().Distinct().ToList();
      await mediator.Publish(new ItemsChangedNotification(changed), cancellationToken);
      return new ClosedTodoDto(todo.Id, closing.Status.ToString(), next?.Id, target?.Name, note);
    }

    /// <summary>When it can't be closed and sent on, closes it without that: a todo that stays open blocks its desk.</summary>
    private protected async Task<ClosedTodoDto> CloseAnyway(Closing closing, CancellationToken cancellationToken) {
      try {
        return await Close(closing, cancellationToken);
      } catch (Exception ex) when (ex is not OperationCanceledException) {
        context.ChangeTracker.Clear();
        return await Close(closing with { SendTo = null, Reason = Lines(closing.Reason, $"Nothing was sent on: {ex.Message}") }, cancellationToken);
      }
    }

    /// <summary>The prompt that the operator got, or would have got.</summary>
    private protected async Task<string> OriginalRequest(Working work) {
      var sent = work.Attempt?.Prop(Cx.ItUserPrompt) ?? "";
      if (sent.Length > 0) return sent;
      var template = work.Todo.Properties.FirstOrDefault(p => p.Name == Cx.ItUserPromptTemplate);
      return string.IsNullOrWhiteSpace(template?.Value) ? work.Todo.Name : await mediator.Send(new RenderFieldTemplate(template.ToDto()));
    }

    private protected static string Describe(Item item) => $"{(AItemType)item.ItemTypeId} item Id:{item.Id} {item.Name}";

    private protected static string Lines(params string?[] lines) =>
      string.Join(Environment.NewLine, lines.Where(l => !string.IsNullOrWhiteSpace(l)));

    private protected static string Required(string? text, string problem) =>
      string.IsNullOrWhiteSpace(text) ? throw new ArgumentException(problem) : text.Trim();

    private Task<Item?> Find(int itemId, CancellationToken cancellationToken) =>
      context.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken);

    // A desk without the property set sends to the machine's log desk, so finished work isn't refused over a setting.
    private async Task<(Item? Target, string? Note)> FindTarget(Item? desk, Item todo, string? sendTo, CancellationToken cancellationToken) {
      if (sendTo == null) return (null, null);
      var desks = context.Items.Include(i => i.Properties).Where(i => !i.IsArchived);
      var id = desk?.PropInt(sendTo) ?? 0;
      var target = await desks.FirstOrDefaultAsync(i => i.Id == id
        && (i.ItemTypeId == (int)AItemType.DeskModel || i.ItemTypeId == (int)AItemType.DeskLogModel), cancellationToken);
      if (target != null) return (target, null);

      target = await desks.Where(i => i.ItemTypeId == (int)AItemType.DeskLogModel)
        .OrderBy(i => i.MachineId == todo.MachineId ? 0 : 1).ThenBy(i => i.Id)
        .FirstOrDefaultAsync(cancellationToken);
      return target == null
        ? (null, $"Nothing was sent on: the desk has no {sendTo}, and there is no log desk.")
        : (target, $"The desk has no {sendTo}, so it went to {target.Name}.");
    }

    private async Task<Item> AddNext(Item todo, Item target, Closing closing, Item? produced, Item? reference, string prompt,
        CancellationToken cancellationToken) {

      var name = produced == null ? BaseName(todo.Name) : $"{(AItemType)produced.ItemTypeId} {produced.Id} {produced.Name}";
      var ending = $"{FromId}{todo.Id}";
      name = closing.NamePrefix + name;
      if (name.Length + ending.Length > Cx.NameFieldMaxLength) name = name[..(Cx.NameFieldMaxLength - ending.Length)];

      var next = await context.AddItemRow(target.Id, target.MachineId, AItemType.TodoModel, name + ending, cancellationToken);
      next.SetProp(Cx.ItUserPromptTemplate, "TodoId: {{model.todo.id}} {{model.todo.name}}" + Environment.NewLine + Literal(prompt));
      next.SetProp(Cx.ItFromTodo, todo.Id.ToString());
      next.SetProp(Cx.ItTodoDepth, (Math.Max(todo.PropInt(Cx.ItTodoDepth), 0) + 1).ToString());
      var about = reference ?? todo;
      next.SetProp(Cx.ItReferenceItem, about.Id.ToString());
      if (next.Properties.FirstOrDefault(p => p.Name == Cx.ItReferenceItem) is { } property) property.ReferenceItemTypeId = about.ItemTypeId;
      context.AddChange(next.Id, session.SessionId, closing.CommandId, ChangeLogExt.Added, null, "");
      return next;
    }

    private void AddReason(Item todo, Closing closing) {
      var before = todo.Prop(Cx.ItCloseReason);
      var after = Lines(before, closing.Reason);
      context.AddChange(todo.Id, session.SessionId, closing.CommandId, Cx.ItCloseReason, before, after);
      todo.SetProp(Cx.ItCloseReason, after);
    }

    // Without what earlier desks added to it, or it would grow at every desk.
    private static string BaseName(string name) {
      if (name.StartsWith(Rejected, StringComparison.Ordinal)) name = name[Rejected.Length..];
      return name.Split(FromId, 2)[0];
    }

    /// <summary>
    /// Text that Scriban leaves alone. Notes are often about code, and that can have {{ in it. The number of % signs
    /// is one that the text doesn't use itself.
    /// </summary>
    internal static string Literal(string text) {
      if (text.Length == 0) return "";
      var marks = "%";
      while (text.Contains("}" + marks + "}")) marks += "%";
      return "{" + marks + "{" + text + "}" + marks + "}";
    }
  }
}
