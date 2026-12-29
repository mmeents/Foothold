using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Items {

  /// <summary>
  /// Copies a database item beside itself, with its notes and properties but not what is below it. What says how far
  /// the work on it is starts again, so the copy of a finished todo is a new one. For the app's menu only.
  /// </summary>
  /// <returns>The id of the copy.</returns>
  public record DuplicateItemCommand(int ItemId, string Name) : IMcpRequest, IRequest<int>;

  public class DuplicateItemCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<DuplicateItemCommand, int> {

    public async Task<int> Handle(DuplicateItemCommand request, CancellationToken cancellationToken) {
      var item = await context.Items.AsNoTracking().Include(i => i.Properties).Include(i => i.Parent)
        .FirstOrDefaultAsync(i => i.Id == request.ItemId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.ItemId} was not found.");
      var type = (AItemType)item.ItemTypeId;
      if (item.Parent is not { } parent || !type.CanBeDuplicated((AItemType)parent.ItemTypeId))
        throw new InvalidOperationException($"A {type} can't be duplicated.");
      var name = request.Name.Trim();
      if (name.Length == 0) throw new ArgumentException("Give it a name.");

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var copy = await context.AddItemRow(parent.Id, item.MachineId, type, name, cancellationToken);
      copy.FilePath = ItemPathExt.NewPath(type, name, parent.FilePath);
      copy.Content = item.Content;
      copy.ContentHash = item.ContentHash;
      foreach (var property in item.Properties.Where(p => !StartsAgain(type, p.Name))) {
        var target = copy.Properties.FirstOrDefault(p => p.Name == property.Name);
        if (target == null) {                                    // one that its type doesn't have by default
          target = new ItemProperty(copy.Id, property.Name, null, property.ValueDataTypeId, null, property.EditorTypeId, property.Rank);
          context.ItemProperties.Add(target);
        }
        target.Value = property.Value;
        target.ValueHash = property.ValueHash;
        target.ReferenceItemTypeId = property.ReferenceItemTypeId;
      }
      context.AddChange(copy.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([parent.Id]), cancellationToken);
      return copy.Id;
    }

    // These keep the default. Ready is one of them, or a running line would take the copy before it can be changed.
    private static bool StartsAgain(AItemType type, string property) => type switch {
      AItemType.DeskModel => property == Cx.ItCurrentTodo,
      AItemType.TodoModel => property is Cx.ItStatus or Cx.ItConfirmedReady or Cx.ItCloseReason or Cx.ItFromTodo or Cx.ItTodoDepth,
      _ => false
    };
  }
}
