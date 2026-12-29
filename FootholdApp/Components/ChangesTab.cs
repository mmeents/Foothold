using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Changes;
using Foothold.Core.Models;
using Foothold.Core.Service;
using FootholdApp.Extensions;

namespace FootholdApp.Components {

  /// <summary>The changes nobody has reviewed yet, newest first, with the selected one side by side below them.</summary>
  public sealed class ChangesTab : TabPage {
    private const string Title = "Changes";
    private const int PollMs = 3000;
    private static readonly Color RemovedColor = Color.FromArgb(255, 224, 224);
    private static readonly Color AddedColor = Color.FromArgb(222, 245, 222);
    private static readonly Color NoLineColor = Color.FromArgb(238, 238, 238);

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = PollMs };
    private readonly Label _status = new() { AutoSize = true, Location = new Point(310, 7) };
    private readonly Button _reviewed = new() { Text = "Reviewed", Location = new Point(3, 2), Size = new Size(120, 28) };
    private readonly Button _allReviewed = new() { Text = "All listed reviewed", Location = new Point(129, 2), Size = new Size(170, 28) };
    private readonly ListView _list = new() {
      Dock = DockStyle.Top, Height = 180, View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = true
    };

    // One grid rather than two editors: both sides scroll together, and only the visible rows are drawn.
    private readonly DataGridView _grid = new() {
      Dock = DockStyle.Fill, VirtualMode = true, ReadOnly = true, RowHeadersVisible = false,
      AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
      CellBorderStyle = DataGridViewCellBorderStyle.None, BackgroundColor = SystemColors.Window,
      ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
      ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText
    };

    private List<DiffRow> _rows = [];
    private HashSet<long> _known = [];
    private ChangeMark? _mark;
    private long? _shownId;
    private bool _busy;
    private bool _filling;
    private bool _failing;

    public event Action<Exception>? Error;

    /// <summary>
    /// Ids of items that changed since the last poll, in this process or another. For database items this is the
    /// only sign of an agent's edit: there is no file for the watcher to see.
    /// </summary>
    /// <remarks>True when a name or path is among the changes: then the paths of items further down changed as well.</remarks>
    public event Action<IReadOnlyCollection<int>, bool>? ItemsChanged;

    public ChangesTab() {
      Text = Title;
      _list.Columns.Add("When", 130);
      _list.Columns.Add("Item", 240);
      _list.Columns.Add("Field", 90);
      _list.Columns.Add("Tool", 150);
      _list.Columns.Add("By", 200);
      _list.SelectedIndexChanged += (_, _) => { if (!_filling) _ = ShowSelectedAsync(); };

      _grid.DefaultCellStyle.Font = new Font("Consolas", 9.5F);
      _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
      AddColumn("", 55);
      AddColumn("Before", null);
      AddColumn("", 55);
      AddColumn("After", null);
      _grid.CellValueNeeded += Grid_CellValueNeeded;
      _grid.CellFormatting += Grid_CellFormatting;

      _reviewed.Click += async (_, _) => await ReviewAsync(_list.SelectedItems.Cast<ListViewItem>());
      _allReviewed.Click += async (_, _) => await ReviewAsync(_list.Items.Cast<ListViewItem>());
      var menu = new Panel { Dock = DockStyle.Top, Height = 32 };
      menu.Controls.AddRange([_reviewed, _allReviewed, _status]);

      // Docked from the last one added to the first.
      Controls.Add(_grid);
      Controls.Add(new Splitter { Dock = DockStyle.Top, Height = 5, BackColor = SystemColors.ActiveCaption });
      Controls.Add(_list);
      Controls.Add(menu);
      _timer.Tick += async (_, _) => await PollAsync();
    }

    /// <summary>Call once the database is ready.</summary>
    public void Start() {
      _timer.Start();
      _ = PollAsync();
    }

    protected override void Dispose(bool disposing) {
      if (disposing) _timer.Dispose();
      base.Dispose(disposing);
    }

    private async Task PollAsync() {
      if (_busy) return;
      _busy = true;
      try {
        var mark = await AppExts.Send(new GetChangeMarkQuery());
        if (mark != _mark) {
          var changes = await AppExts.Send(new GetUnreviewedChangesQuery());
          if (IsDisposed) return;
          var isFirst = _mark == null;           // the tree was loaded just before
          var fresh = changes.Where(c => !_known.Contains(c.Id)).ToList();
          var isRenamed = fresh.Any(c => c.Field is ChangeLogExt.Name or ChangeLogExt.FilePath);
          var changedItems = fresh.SelectMany(c => new[] { c.ItemId, c.ParentId ?? c.ItemId }).ToHashSet();   // a new item isn't in the tree, its parent is
          _known = changes.Select(c => c.Id).ToHashSet();
          Fill(changes);
          Text = mark.Count == 0 ? Title : $"{Title} ({mark.Count})";
          _mark = mark;
          if (!isFirst && changedItems.Count > 0) ItemsChanged?.Invoke(changedItems, isRenamed);
        }
        _failing = false;
      } catch (Exception ex) {
        if (!_failing) Error?.Invoke(ex);        // once, not every few seconds while the server is away
        _failing = true;
      } finally {
        _busy = false;
      }
    }

    // Keeps the selection. When the selected change is gone, the next one takes its place, so you can work down the list.
    private void Fill(List<ChangeDto> changes) {
      var selected = _list.SelectedItems.Cast<ListViewItem>().Select(i => ((ChangeDto)i.Tag!).Id).ToHashSet();
      var at = _list.SelectedIndices.Count > 0 ? _list.SelectedIndices[0] : -1;
      _filling = true;
      _list.BeginUpdate();
      try {
        _list.Items.Clear();
        foreach (var c in changes) {
          var item = new ListViewItem([
            c.CreatedUtc.ToLocalTime().ToString("MM/dd HH:mm:ss"), $"{c.ItemId} {c.ItemName}", c.Field, c.Tool, $"{c.Provider} for {c.UserName}"
          ]) { Tag = c, Selected = selected.Contains(c.Id) };
          _list.Items.Add(item);
        }
        if (at >= 0 && changes.Count > 0 && !changes.Any(c => selected.Contains(c.Id)))
          _list.Items[Math.Min(at, changes.Count - 1)].Selected = true;
      } finally {
        _list.EndUpdate();
        _filling = false;
      }
      _ = ShowSelectedAsync();
    }

    private async Task ShowSelectedAsync() {
      var change = _list.SelectedItems.Count == 0 ? null : (ChangeDto)_list.SelectedItems[0].Tag!;
      if (change?.Id == _shownId) return;
      _shownId = change?.Id;
      _status.Text = "";
      ShowRows([]);
      if (change == null) return;
      if (!change.HasText) {
        _status.Text = "Logged without its value, because it can hold a password or key.";
        return;
      }
      try {
        var text = await AppExts.Send(new GetChangeTextQuery(change.Id));
        var rows = await Task.Run(() => LineDiff.Compare(text?.Before, text?.After));
        if (IsDisposed || _shownId != change.Id) return;     // another one was selected meanwhile
        ShowRows(rows);
        var count = rows.Count(r => r.Kind != DiffKind.Same);
        _status.Text = count == 0 ? "Only line endings changed." : $"{count} {(count == 1 ? "line differs" : "lines differ")}.";
      } catch (Exception ex) {
        if (_shownId == change.Id) _shownId = null;          // selecting it again retries
        Error?.Invoke(ex);
      }
    }

    private async Task ReviewAsync(IEnumerable<ListViewItem> items) {
      var ids = items.Select(i => ((ChangeDto)i.Tag!).Id).ToList();
      if (ids.Count == 0) return;
      try {
        await AppExts.Send(new ReviewChangesCommand(ids));
        await PollAsync();
      } catch (Exception ex) {
        Error?.Invoke(ex);
      }
    }

    private void ShowRows(List<DiffRow> rows) {
      _grid.RowCount = 0;
      _rows = rows;
      _grid.RowCount = rows.Count;
      var first = rows.FindIndex(r => r.Kind != DiffKind.Same);
      if (first > 3 && _grid.DisplayedRowCount(false) > 0) _grid.FirstDisplayedScrollingRowIndex = first - 3;
      _grid.ClearSelection();
    }

    private void AddColumn(string title, int? width) {
      var column = new DataGridViewTextBoxColumn { HeaderText = title, SortMode = DataGridViewColumnSortMode.NotSortable };
      if (width is int w) {
        column.Width = w;
        column.DefaultCellStyle.ForeColor = Color.Gray;
        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
      } else {
        column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
      }
      _grid.Columns.Add(column);
    }

    private void Grid_CellValueNeeded(object? sender, DataGridViewCellValueEventArgs e) {
      if (e.RowIndex < 0 || e.RowIndex >= _rows.Count) return;
      var row = _rows[e.RowIndex];
      e.Value = e.ColumnIndex switch {
        0 => row.LeftLine?.ToString() ?? "",
        1 => row.Left.Replace("\t", "    "),
        2 => row.RightLine?.ToString() ?? "",
        _ => row.Right.Replace("\t", "    ")
      };
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e) {
      if (e.RowIndex < 0 || e.RowIndex >= _rows.Count || e.CellStyle == null) return;
      var row = _rows[e.RowIndex];
      if (row.Kind == DiffKind.Same) return;
      var isLeft = e.ColumnIndex < 2;
      e.CellStyle.BackColor = (isLeft ? row.LeftLine : row.RightLine) == null ? NoLineColor : isLeft ? RemovedColor : AddedColor;
    }
  }
}
