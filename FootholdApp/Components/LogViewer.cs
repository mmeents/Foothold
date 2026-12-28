using FastColoredTextBoxNS;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Logs;
using FootholdApp.Extensions;

namespace FootholdApp.Components {

  /// <summary>
  /// The MediatorLogs as the calls happen, from every process on this database, with the selected call's input and
  /// output below. Only asks the server while it can be seen.
  /// </summary>
  public sealed class LogViewer : Panel {
    private const int PollMs = 1000;
    private const int PageSize = 500;
    private const int SlowMs = 1000;
    // Two processes write at once, so a lower id can turn up after a higher one. Each poll looks this far back.
    private const int LookBack = 100;

    private sealed class BufferedListView : ListView {
      public BufferedListView() => DoubleBuffered = true;     // or it flickers with every new row
    }

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = PollMs };
    private readonly CheckBox _live = new() { Text = "Live", Checked = true, AutoSize = true, Location = new Point(6, 5) };
    private readonly CheckBox _hideScans = new() { Text = "Hide folder scans", AutoSize = true, Location = new Point(80, 5) };
    private readonly BufferedListView _list = new() {
      Dock = DockStyle.Fill, View = View.Details, VirtualMode = true, FullRowSelect = true, MultiSelect = false, HideSelection = false
    };
    private readonly FastColoredTextBox _input = NewTextBox();
    private readonly FastColoredTextBox _output = NewTextBox();

    private readonly List<MediatorLogRow> _rows = [];         // newest first; the index is the list's row
    private int? _shownId;
    private bool _hasOlder = true;
    private bool _startOver;
    private bool _busy;
    private bool _restoring;
    private bool _failing;

    public event Action<Exception>? Error;

    public LogViewer() {
      Dock = DockStyle.Fill;
      _list.Columns.Add("Id", 70, HorizontalAlignment.Right);
      _list.Columns.Add("Called", 140);
      _list.Columns.Add("Op", 260);
      _list.Columns.Add("ms", 60, HorizontalAlignment.Right);
      _list.Columns.Add("OK", 40);
      _list.Columns.Add("By", 150);
      _list.Columns.Add("Error", 400);
      _list.RetrieveVirtualItem += List_RetrieveVirtualItem;
      _list.SelectedIndexChanged += async (_, _) => await ShowSelectedAsync();
      _hideScans.CheckedChanged += async (_, _) => { _startOver = true; await RefreshAsync(); };
      _timer.Tick += async (_, _) => { if (Visible && (_live.Checked || _startOver)) await RefreshAsync(); };

      // Sized before the splitters are placed, since a new SplitContainer is too small for them.
      var texts = new SplitContainer { Size = new Size(800, 300), SplitterDistance = 400 };
      texts.Dock = DockStyle.Fill;
      texts.Panel1.Controls.Add(_input);
      texts.Panel2.Controls.Add(_output);
      var main = new SplitContainer { Size = new Size(800, 600), Orientation = Orientation.Horizontal, SplitterDistance = 300 };
      main.Dock = DockStyle.Fill;
      main.Panel1.Controls.Add(_list);
      main.Panel2.Controls.Add(texts);
      var menu = new Panel { Dock = DockStyle.Top, Height = 32 };
      menu.Controls.Add(_live);
      menu.Controls.Add(_hideScans);
      Controls.Add(main);
      Controls.Add(menu);                                     // last, so it is docked first
    }

    /// <summary>Call once the database is ready.</summary>
    public void Start() => _timer.Start();

    protected override void Dispose(bool disposing) {
      if (disposing) _timer.Dispose();
      base.Dispose(disposing);
    }

    /// <summary>Puts new calls on top. Keeps the selection, and your place if you have scrolled down.</summary>
    private Task RefreshAsync() => RunAsync(async () => {
      if (_startOver) Clear();
      int? newest = _rows.Count > 0 ? _rows[0].Id : null;
      var found = await AppExts.Send(new GetMediatorLogsQuery(newest - LookBack, null, _hideScans.Checked, PageSize));
      if (IsDisposed || _startOver) return;                   // the filter changed meanwhile; the next poll does it

      if (found.Count == PageSize && found[^1].Id > newest) Clear();   // more than a page behind: don't leave a gap
      var known = _rows.TakeWhile(r => r.Id > newest - LookBack).Select(r => r.Id).ToHashSet();
      var added = found.Where(r => !known.Contains(r.Id)).ToList();
      if (added.Count == 0) return;

      var top = _list.VirtualListSize > 0 ? _list.TopItem?.Index ?? 0 : 0;
      var isLate = _rows.Count > 0 && added[^1].Id < _rows[0].Id;
      _rows.InsertRange(0, added);
      if (isLate) _rows.Sort((a, b) => b.Id.CompareTo(a.Id));
      _list.VirtualListSize = _rows.Count;
      RestoreSelection();
      if (top > 0 && top + added.Count < _rows.Count) _list.TopItem = _list.Items[top + added.Count];
      _list.Invalidate();
    });

    private Task LoadOlderAsync() => RunAsync(async () => {
      if (!_hasOlder || _rows.Count == 0) return;
      var older = await AppExts.Send(new GetMediatorLogsQuery(null, _rows[^1].Id, _hideScans.Checked, PageSize));
      if (IsDisposed || _startOver) return;
      _hasOlder = older.Count == PageSize;
      if (older.Count == 0) return;
      _rows.AddRange(older);
      _list.VirtualListSize = _rows.Count;
    });

    // One query at a time. What is skipped, the next poll makes up for.
    private async Task RunAsync(Func<Task> load) {
      if (_busy) return;
      _busy = true;
      try {
        await load();
        _failing = false;
      } catch (Exception ex) {
        if (!_failing) Error?.Invoke(ex);                     // once, not every second while the server is away
        _failing = true;
      } finally {
        _busy = false;
      }
    }

    private void Clear() {
      _startOver = false;
      _hasOlder = true;
      _list.VirtualListSize = 0;
      _rows.Clear();
    }

    private void List_RetrieveVirtualItem(object? sender, RetrieveVirtualItemEventArgs e) {
      var r = _rows[e.ItemIndex];
      var item = new ListViewItem(new[] {
        r.Id.ToString(), r.CalledAt.ToLocalTime().ToString("MM-dd HH:mm:ss.fff"), r.OpName, r.DurationMs.ToString(),
        r.Success ? "✓" : "✗", $"{r.SessionId} {r.Provider}", r.ErrorStart ?? ""
      });
      if (!r.Success) item.ForeColor = Color.Firebrick;
      else if (r.DurationMs >= SlowMs) item.ForeColor = Color.DarkOrange;
      e.Item = item;

      if (e.ItemIndex >= _rows.Count - 50 && _hasOlder && !_busy) BeginInvoke(() => { _ = LoadOlderAsync(); });
    }

    // New rows push the selected one down, but a virtual list keeps the index selected rather than the row.
    private void RestoreSelection() {
      if (_shownId == null) return;
      var index = _rows.FindIndex(r => r.Id == _shownId);
      _restoring = true;
      try {
        _list.SelectedIndices.Clear();
        if (index >= 0) _list.SelectedIndices.Add(index);
      } finally {
        _restoring = false;
      }
    }

    private async Task ShowSelectedAsync() {
      if (_restoring || _list.SelectedIndices.Count == 0) return;
      var id = _rows[_list.SelectedIndices[0]].Id;
      if (id == _shownId) return;                             // reloading would lose your place in the text
      _shownId = id;
      try {
        var text = await AppExts.Send(new GetMediatorLogTextQuery(id));
        if (IsDisposed || _shownId != id) return;             // another one was selected meanwhile
        Show(_input, text?.InputJson.TryToPretty());
        Show(_output, text?.OutputJson?.TryToPretty() ?? text?.ErrorMsg);
      } catch (Exception ex) {
        if (_shownId == id) _shownId = null;
        Error?.Invoke(ex);
      }
    }

    private static void Show(FastColoredTextBox box, string? text) {
      box.ReadOnly = false;                                   // the same order as Form1 uses for edContent
      box.Text = text ?? "";
      box.ReadOnly = true;
    }

    private static FastColoredTextBox NewTextBox() => new() {
      Dock = DockStyle.Fill, ReadOnly = true, WordWrap = true, ShowLineNumbers = false
    };
  }
}
