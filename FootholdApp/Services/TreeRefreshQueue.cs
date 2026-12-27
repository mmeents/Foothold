using Foothold.Core.Handlers.Items;
using MediatR;

namespace FootholdApp.Services {

  /// <summary>
  /// Collects changed parents from any thread until the form's timer picks them up on the UI thread.
  /// A burst of notifications becomes one refresh, and nothing has to Invoke into the form.
  /// </summary>
  public sealed class TreeRefreshQueue : INotificationHandler<ItemsChangedNotification> {
    private readonly object _sync = new();
    private HashSet<int> _parentIds = new();

    public Task Handle(ItemsChangedNotification notification, CancellationToken cancellationToken) {
      lock (_sync) _parentIds.UnionWith(notification.ParentIds);
      return Task.CompletedTask;
    }

    /// <summary>Takes everything queued so far and leaves the queue empty.</summary>
    public IReadOnlyCollection<int> Drain() {
      lock (_sync) {
        if (_parentIds.Count == 0) return Array.Empty<int>();
        var ids = _parentIds;
        _parentIds = new();
        return ids;
      }
    }
  }
}
