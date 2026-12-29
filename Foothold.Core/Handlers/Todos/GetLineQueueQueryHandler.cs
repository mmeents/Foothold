using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Todos {

  /// <summary>
  /// The todos that a gateway's line can run now, the next one first. A desk's operator has one model, and that is on
  /// one gateway, so no todo is in two queues. Not IMcpRequest, because the app polls it.
  /// </summary>
  /// <remarks>
  /// Todos that were started come first. Those are the ones to retry, and the ones that were running when the app
  /// closed. Desks that are not enabled are left out: people and other agents work on those.
  /// </remarks>
  public record GetLineQueueQuery(int GatewayId) : IRequest<List<QueuedTodoDto>>;

  public record QueuedTodoDto(int Id, string Name, int DeskId, string DeskName, bool IsStarted);

  public class GetLineQueueQueryHandler(FootholdDb context) : IRequestHandler<GetLineQueueQuery, List<QueuedTodoDto>> {

    public async Task<List<QueuedTodoDto>> Handle(GetLineQueueQuery request, CancellationToken cancellationToken) {
      var models = await context.Items.Where(i => i.ParentId == request.GatewayId && !i.IsArchived).Select(i => i.Id).ToListAsync(cancellationToken);
      var members = await PointingAt(models, AItemType.TeamMemberModel, Cx.ItPresence, cancellationToken);
      var deskIds = await PointingAt(members, AItemType.DeskModel, Cx.ItOperator, cancellationToken);
      if (deskIds.Count == 0) return [];

      var desks = (await context.Items.AsNoTracking().Include(i => i.Properties).Where(i => deskIds.Contains(i.Id)).ToListAsync(cancellationToken))
        .Where(d => d.Prop(Cx.ItEnabled).AsBoolean()).ToDictionary(d => d.Id);
      var enabledIds = desks.Keys.ToList();
      var open = new List<string> { ((int)AItemType.TodoNotStarted).ToString(), ((int)AItemType.TodoInProgress).ToString() };
      var todos = await context.Items.AsNoTracking().Include(i => i.Properties)
        .Where(i => i.ParentId != null && enabledIds.Contains(i.ParentId.Value) && i.ItemTypeId == (int)AItemType.TodoModel && !i.IsArchived
          && i.Properties.Any(p => p.Name == Cx.ItStatus && p.Value != null && open.Contains(p.Value)))
        .ToListAsync(cancellationToken);

      return todos.GroupBy(t => t.ParentId!.Value).SelectMany(onDesk => {
        // While a desk works on a todo, its others wait.
        var current = onDesk.FirstOrDefault(t => t.Id == desks[onDesk.Key].PropInt(Cx.ItCurrentTodo));
        return (current != null ? [current] : onDesk.AsEnumerable())
          .Where(t => IsStarted(t) || t.Prop(Cx.ItConfirmedReady).AsBoolean())
          .Select(t => new QueuedTodoDto(t.Id, t.Name, onDesk.Key, desks[onDesk.Key].Name, IsStarted(t)));
      }).OrderByDescending(t => t.IsStarted).ThenBy(t => t.Id).ToList();
    }

    private static bool IsStarted(Item todo) => todo.PropInt(Cx.ItStatus) == (int)AItemType.TodoInProgress;

    /// <summary>The items of a type whose property has one of these ids as its value.</summary>
    private async Task<List<int>> PointingAt(List<int> ids, AItemType type, string property, CancellationToken cancellationToken) {
      if (ids.Count == 0) return [];
      var values = ids.Select(id => id.ToString()).ToList();
      return await context.ItemProperties
        .Where(p => p.Name == property && p.Value != null && values.Contains(p.Value) && p.Item.ItemTypeId == (int)type && !p.Item.IsArchived)
        .Select(p => p.ItemId).ToListAsync(cancellationToken);
    }
  }
}
