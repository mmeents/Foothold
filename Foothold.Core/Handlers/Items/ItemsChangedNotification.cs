using MediatR;

namespace Foothold.Core.Handlers.Items {

  /// <summary>
  /// Children of these items were added, removed, moved or changed, and the change is already saved.
  /// Publish it after SaveChanges. It only reaches handlers in the same process.
  /// </summary>
  public record ItemsChangedNotification(IReadOnlyCollection<int> ParentIds) : INotification;
}
