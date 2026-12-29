using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Todos {

  /// <summary>
  /// Archives a desk's todos with their attempts: only the completed ones, or all of them. One that is being worked on
  /// always stays, because its operator's tools are unlocked by it. For the app's menu only. Not in ACmd, so no agent
  /// can be given it.
  /// </summary>
  public record ClearDeskCommand(int DeskId, bool OnlyCompleted) : IMcpRequest, IRequest<ClearedDeskDto>;

  /// <param name="Archived">How many todos went, without counting their attempts.</param>
  /// <param name="Working">How many stayed because they are being worked on.</param>
  public record ClearedDeskDto(int Archived, int Working);

  public class ClearDeskCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<ClearDeskCommand, ClearedDeskDto> {

    public async Task<ClearedDeskDto> Handle(ClearDeskCommand request, CancellationToken cancellationToken) {
      var deskId = request.DeskId;
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      // The same lock as ClaimTodo, so a line can't start a todo while it is archived.
      await context.Items.FromSql($"SELECT * FROM Items WITH (UPDLOCK) WHERE Id = {deskId}").AsNoTracking().ToListAsync(cancellationToken);
      if (!await context.Items.AnyAsync(i => i.Id == deskId && !i.IsArchived
          && (i.ItemTypeId == (int)AItemType.DeskModel || i.ItemTypeId == (int)AItemType.DeskLogModel), cancellationToken))
        throw new InvalidOperationException($"There is no desk with id {deskId}.");

      var current = (await context.ItemProperties.Where(p => p.ItemId == deskId && p.Name == Cx.ItCurrentTodo)
        .Select(p => p.Value).FirstOrDefaultAsync(cancellationToken)).AsInt32();
      var statuses = (await context.ItemProperties
        .Where(p => p.Item.ParentId == deskId && !p.Item.IsArchived && p.Item.ItemTypeId == (int)AItemType.TodoModel && p.Name == Cx.ItStatus)
        .Select(p => new { p.ItemId, p.Value }).ToListAsync(cancellationToken))
        .ToLookup(p => p.ItemId, p => (AItemType)p.Value.AsInt32());
      var todos = await context.Items
        .Where(i => i.ParentId == deskId && !i.IsArchived && i.ItemTypeId == (int)AItemType.TodoModel)
        .ToListAsync(cancellationToken);

      AItemType StatusOf(int todoId) => statuses[todoId].FirstOrDefault();
      bool IsWorking(int todoId) => StatusOf(todoId) == AItemType.TodoInProgress || (todoId == current && StatusOf(todoId).IsOpenTodo());

      var working = todos.Count(t => IsWorking(t.Id));
      var going = todos.Where(t => request.OnlyCompleted ? StatusOf(t.Id) == AItemType.TodoCompleteForward : !IsWorking(t.Id)).ToList();
      if (going.Count == 0) return new ClearedDeskDto(0, working);

      foreach (var todo in going) {
        context.AddChange(todo.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Removed, "", null);
        todo.IsArchived = true;
      }
      await context.ArchiveBelow(going.Select(t => t.Id).ToList(), cancellationToken);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([deskId]), cancellationToken);
      return new ClearedDeskDto(going.Count, working);
    }
  }
}
