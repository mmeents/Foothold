using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Todos;
using Foothold.Core.Service;
using FootholdApp.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace FootholdApp.Components {

  /// <summary>The lines of this machine, one for every gateway that is on. Below them the selected line's queue, and what its operator would be told.</summary>
  public sealed class LinesTab : TabPage {
    private const int PollMs = 1000;
    private const int ReloadEvery = 3;                           // the statuses are in memory, the rest comes from the database

    private readonly IServiceScopeFactory _scopes;
    private readonly Action<string> _log;
    private readonly Dictionary<int, TodoLine> _lines = [];
    private readonly Dictionary<int, List<QueuedTodoDto>> _queues = [];
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = PollMs };
    private readonly Button _start = new() { Text = "Start", Location = new Point(3, 2), Size = new Size(100, 28), Enabled = false };
    private readonly Button _stop = new() { Text = "Stop after this one", Location = new Point(109, 2), Size = new Size(160, 28), Enabled = false };
    private readonly Button _stopNow = new() { Text = "Stop now", Location = new Point(275, 2), Size = new Size(100, 28), Enabled = false };
    private readonly ListView _lineList = NewList(130);
    private readonly ListView _queue = NewList(180);
    private readonly TextBox _preview = new() {
      Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = true,
      BackColor = SystemColors.Window, Font = new Font("Consolas", 9.5F)
    };
    private int _ticks;
    private int _shownTodoId;
    private bool _busy;
    private bool _failing;

    public LinesTab(IServiceScopeFactory scopes, Action<string> log) {
      _scopes = scopes;
      _log = log;
      Text = "Lines";
      AddColumns(_lineList, ("Line", 160), ("Todos", 60), ("State", 90), ("For", 70), ("Todo", 320), ("Last", 700));
      AddColumns(_queue, ("Todo", 70), ("Name", 420), ("Desk", 220), ("", 100));
      _lineList.MultiSelect = false;
      _queue.MultiSelect = false;
      _lineList.SelectedIndexChanged += async (_, _) => { ShowButtons(); await ShowQueueAsync(); };
      _queue.SelectedIndexChanged += async (_, _) => await PreviewAsync();
      _start.Click += (_, _) => Act(l => l.Start());
      _stop.Click += (_, _) => Act(l => l.Stop());
      _stopNow.Click += (_, _) => Act(l => _ = l.StopNow());

      var menu = new Panel { Dock = DockStyle.Top, Height = 32 };
      menu.Controls.AddRange([_start, _stop, _stopNow]);
      // Docked from the last one added to the first.
      Controls.Add(_preview);
      Controls.Add(new Splitter { Dock = DockStyle.Top, Height = 5, BackColor = SystemColors.ActiveCaption });
      Controls.Add(_queue);
      Controls.Add(new Splitter { Dock = DockStyle.Top, Height = 5, BackColor = SystemColors.ActiveCaption });
      Controls.Add(_lineList);
      Controls.Add(menu);
      _timer.Tick += async (_, _) => {
        ShowStatuses();
        if (_ticks++ % ReloadEvery == 0 && Visible) await ReloadAsync();
      };
    }

    /// <summary>Call once the database is ready. No line starts by itself.</summary>
    public void Start() {
      _timer.Start();
      _ = ReloadAsync();
    }

    public bool IsWorking => _lines.Values.Any(l => l.Status.TodoId != 0);

    /// <summary>For when the app closes: an operator would go on without it. Waits a moment, so the attempts are saved.</summary>
    public void StopAll() {
      _timer.Stop();
      Task.WaitAll(_lines.Values.Select(l => l.StopNow()).ToArray(), TimeSpan.FromSeconds(5));
    }

    protected override void Dispose(bool disposing) {
      if (disposing) _timer.Dispose();
      base.Dispose(disposing);
    }

    private TodoLine? Selected => _lineList.SelectedItems.Count == 0 ? null : (TodoLine)_lineList.SelectedItems[0].Tag!;

    private void Act(Action<TodoLine> action) {
      if (Selected is not { } line) return;
      action(line);
      ShowStatuses();
    }

    private async Task ReloadAsync() {
      if (_busy) return;
      _busy = true;
      try {
        await ReloadLinesAsync();
        foreach (var id in _lines.Keys.ToList()) _queues[id] = await AppExts.Send(new GetLineQueueQuery(id));
        if (IsDisposed) return;
        ShowStatuses();
        if (Selected == null && _lineList.Items.Count > 0) {       // the first one that has work, or else the first one
          var rows = _lineList.Items.Cast<ListViewItem>().ToList();
          (rows.FirstOrDefault(r => QueueOf((TodoLine)r.Tag!).Count > 0) ?? rows[0]).Selected = true;
        }
        await ShowQueueAsync();
        _failing = false;
      } catch (Exception ex) {
        if (!_failing) _log("Lines: " + ex.Message);             // once, not every few seconds while the server is away
        _failing = true;
      } finally {
        _busy = false;
      }
    }

    private async Task ReloadLinesAsync() {
      var gateways = await AppExts.Send(new GetLineGatewaysQuery());
      if (IsDisposed) return;
      foreach (var g in gateways.Where(g => !_lines.ContainsKey(g.Id)))
        _lines[g.Id] = new TodoLine(g.Id, g.Name, _scopes, _log, AppPathExt.CommonAppPath);
      // One whose gateway was turned off stays until it has stopped.
      foreach (var gone in _lines.Values.Where(l => gateways.All(g => g.Id != l.GatewayId)).ToList()) {
        if (gone.Status.State == LineState.Stopped) _lines.Remove(gone.GatewayId);
        else gone.Stop();
      }
    }

    private List<QueuedTodoDto> QueueOf(TodoLine line) => _queues.GetValueOrDefault(line.GatewayId) ?? [];

    private async Task ShowQueueAsync() {
      Fill(_queue, Selected is { } line ? QueueOf(line) : [], t => t.Id, t => [t.Id.ToString(), t.Name, t.DeskName, t.IsStarted ? "started" : ""]);
      await PreviewAsync();
    }

    private void ShowStatuses() {
      Fill(_lineList, _lines.Values.ToList(), l => l, l => {
        var s = l.Status;
        var time = DateTime.UtcNow - s.SinceUtc;
        return [l.Name, QueueOf(l).Count.ToString(), s.State.ToString(), s.TodoId == 0 ? "" : $"{(int)time.TotalMinutes}:{time.Seconds:00}", s.Todo, s.Last];
      });
      ShowButtons();
    }

    private void ShowButtons() {
      var status = Selected?.Status;
      _start.Enabled = status?.State == LineState.Stopped;
      _stop.Enabled = status?.State is LineState.Working or LineState.Waiting;
      _stopNow.Enabled = status != null && status.State != LineState.Stopped;
    }

    private async Task PreviewAsync() {
      var todoId = _queue.SelectedItems.Count == 0 ? 0 : (int)_queue.SelectedItems[0].Tag!;
      if (todoId == _shownTodoId) return;
      _shownTodoId = todoId;
      _preview.Text = "";
      if (todoId == 0) return;
      try {
        var p = await AppExts.Send(new PreviewTodoQuery(todoId));
        if (IsDisposed || _shownTodoId != todoId || p == null) return;
        _preview.Text = string.Join(Environment.NewLine,
          $"Todo {p.TodoId} {p.Name}", $"{p.Operator} at {p.Desk}", $"Tools: {string.Join(", ", p.Tools)}", "",
          "--- Instructions ---", p.Instructions, "", "--- Request ---", p.Request).ReplaceLineEndings();
      } catch (Exception ex) {
        _shownTodoId = 0;                                        // selecting it again retries
        _log("Lines: " + ex.Message);
      }
    }

    #region Lists
    private static ListView NewList(int height) => new() {
      Dock = DockStyle.Top, Height = height, View = View.Details, FullRowSelect = true, HideSelection = false
    };

    private static void AddColumns(ListView list, params (string Title, int Width)[] columns) {
      foreach (var (title, width) in columns) list.Columns.Add(title, width);
    }

    // Changes only what is different. Filling it again every second would flicker and lose the selection.
    private static void Fill<T>(ListView list, List<T> rows, Func<T, object> key, Func<T, string[]> cells) {
      var keys = rows.Select(key).ToList();
      if (!list.Items.Cast<ListViewItem>().Select(i => i.Tag!).SequenceEqual(keys)) {
        var selected = list.SelectedItems.Count == 0 ? null : list.SelectedItems[0].Tag;
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var row in rows) list.Items.Add(new ListViewItem(cells(row)) { Tag = key(row), Selected = key(row).Equals(selected) });
        list.EndUpdate();
        return;
      }
      for (var r = 0; r < rows.Count; r++) {
        var texts = cells(rows[r]);
        for (var c = 0; c < texts.Length; c++) {
          var cell = list.Items[r].SubItems[c];
          if (cell.Text != texts[c]) cell.Text = texts[c];
        }
      }
    }
    #endregion
  }
}
