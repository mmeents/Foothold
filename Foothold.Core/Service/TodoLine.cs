using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Todos;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Foothold.Core.Service {

  public enum LineState {
    Stopped,
    /// <summary>Nothing to do. It looks again every few seconds.</summary>
    Waiting,
    Working,
    /// <summary>Working on its last todo.</summary>
    Stopping
  }

  /// <param name="TodoId">What it is working on, or 0.</param>
  /// <param name="Last">What happened last.</param>
  public sealed record LineStatus(LineState State, int TodoId, string Todo, DateTime SinceUtc, string Last);

  /// <summary>
  /// Runs the todos of one gateway, one at a time. Lines of different gateways don't wait for each other. It keeps
  /// going when its queue is empty, because another line can send it work.
  /// </summary>
  /// <remarks>Works on the thread pool. Status can be read from any thread, and log is called from any.</remarks>
  /// <param name="lockFolder">Holds a file while the line runs, so a second Foothold can't run the same one.</param>
  public sealed class TodoLine(int gatewayId, string name, IServiceScopeFactory scopes, Action<string> log, string lockFolder) {
    private const int MaxLast = 300;
    private readonly object _gate = new();
    private CancellationTokenSource _afterThis = new();
    private CancellationTokenSource _atOnce = new();
    private Task _task = Task.CompletedTask;
    private volatile LineStatus _status = new(LineState.Stopped, 0, "", DateTime.UtcNow, "");

    public int GatewayId => gatewayId;
    public string Name => name;
    public TimeSpan IdleTime { get; init; } = TimeSpan.FromSeconds(5);
    /// <summary>How long to leave a todo alone that couldn't be started.</summary>
    public TimeSpan SkipTime { get; init; } = TimeSpan.FromMinutes(1);

    public LineStatus Status {
      get {
        var status = _status;
        return status.State is LineState.Working or LineState.Waiting && _afterThis.IsCancellationRequested ? status with { State = LineState.Stopping } : status;
      }
    }

    public void Start() {
      lock (_gate) {
        if (_status.State != LineState.Stopped) return;          // not the task: that ends a moment later
        _atOnce = new CancellationTokenSource();
        _afterThis = CancellationTokenSource.CreateLinkedTokenSource(_atOnce.Token);
        Set(LineState.Waiting, null, "Started.");
        var (afterThis, atOnce) = (_afterThis.Token, _atOnce.Token);
        _task = Task.Run(() => Run(afterThis, atOnce), CancellationToken.None);
      }
    }

    /// <summary>Lets the operator finish the todo first.</summary>
    public void Stop() => _afterThis.Cancel();

    /// <summary>Stops the operator too. Its todo is the first one next time. The task ends when all of it is saved.</summary>
    public Task StopNow() {
      _atOnce.Cancel();
      return _task;
    }

    private async Task Run(CancellationToken afterThis, CancellationToken atOnce) {
      var ending = "Stopped.";
      try {
        using var only = TakeLock();
        var skipped = new Dictionary<int, DateTime>();
        while (!afterThis.IsCancellationRequested) {
          var queue = await Send(new GetLineQueueQuery(gatewayId), atOnce);
          var next = queue.FirstOrDefault(t => !skipped.TryGetValue(t.Id, out var until) || until <= DateTime.UtcNow);
          if (next == null) {
            if (_status.State != LineState.Waiting) Set(LineState.Waiting, null, _status.Last);
            await Task.Delay(IdleTime, afterThis);
            continue;
          }

          Set(LineState.Working, next, _status.Last);
          log($"{name}: todo {next.Id} {next.Name} on {next.DeskName}.");
          var result = await Send(new RunTodoCommand(next.Id), atOnce);
          var last = $"Todo {next.Id} {Describe(result.Outcome)}: {result.Message.ReplaceLineEndings(" ").Clip(MaxLast)}";
          log($"{name}: {last}");
          Set(LineState.Working, next, last);
          if (result.Outcome == RunTodoOutcome.NotStarted) skipped[next.Id] = DateTime.UtcNow + SkipTime;
          if (result.Outcome == RunTodoOutcome.GatewayFailed) {
            ending = "Stopped by an error. " + last;
            return;
          }
        }
        ending = _status.Last.Length > 0 ? _status.Last : ending;
      } catch (OperationCanceledException) {
        if (_status.State == LineState.Working) ending = $"Todo {_status.TodoId} was stopped. It is the first one next time.";
      } catch (Exception ex) {
        ending = "Stopped by an error. " + ex.Message;
      } finally {
        Set(LineState.Stopped, null, ending);
        log($"{name}: {ending}");
      }
    }

    private static string Describe(RunTodoOutcome outcome) => outcome switch {
      RunTodoOutcome.Closed => "is closed",
      RunTodoOutcome.TryAgain => "was not closed, trying again",
      RunTodoOutcome.GaveUp => "failed",
      RunTodoOutcome.NotStarted => "could not start",
      _ => "ran into a gateway error"
    };

    private void Set(LineState state, QueuedTodoDto? todo, string last) =>
      _status = new LineStatus(state, todo?.Id ?? 0, todo == null ? "" : $"{todo.Id} {todo.Name} on {todo.DeskName}", DateTime.UtcNow, last);

    // Every step in a scope of its own, or one database context would live as long as the line.
    private async Task<T> Send<T>(IRequest<T> request, CancellationToken cancellationToken) {
      await using var scope = scopes.CreateAsyncScope();
      return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, cancellationToken);
    }

    private FileStream TakeLock() {
      try {
        return new FileStream(Path.Combine(lockFolder, $"line{gatewayId}.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1,
          FileOptions.DeleteOnClose);
      } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
        throw new InvalidOperationException($"Another Foothold on this machine is probably running this line. {ex.Message}", ex);
      }
    }
  }
}
