using FastColoredTextBoxNS;
using FastColoredTextBoxNS.Types;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Models;
using Foothold.Core.Service;
using FootholdApp.Extensions;

namespace FootholdApp.Components {

  /// <summary>
  /// The agents' two searches for a person: the lines that have a text, or the items that have it in their name. The
  /// selected one's whole text is below, at the line that was found. A plain number also finds the item with that id.
  /// </summary>
  public sealed class FindTab : TabPage {
    private static readonly Brush FoundBrush = new SolidBrush(Color.FromArgb(255, 246, 190));

    /// <param name="Line">Counted from 1. 0 when the item was found by its name or id.</param>
    private sealed record Hit(int Id, int Line);

    /// <summary>What the rows in the list were found with, since the boxes above can have changed after it.</summary>
    private sealed record Asked(string Text, bool InNames, int InItemId, string InItem, string NameContains, bool MatchCase) {
      public StringComparison Comparison => MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    }

    private readonly TextBox _text = new() { Width = 340 };
    private readonly Button _find = new() { Text = "Find", Size = new Size(80, 28) };
    private readonly RadioButton _inContent = new() { Text = "Content", Checked = true, AutoSize = true };
    private readonly RadioButton _inNames = new() { Text = "Names", AutoSize = true };
    private readonly CheckBox _inSelected = new() { Text = "Only in the selected tree item", AutoSize = true };
    private readonly CheckBox _matchCase = new() { Text = "Match case", AutoSize = true };
    private readonly TextBox _nameContains = new() { Width = 110 };
    private readonly Button _more = new() { Text = "More", Size = new Size(80, 28), Visible = false };
    private readonly Label _status = new() { Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly ListView _list = new() {
      Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false
    };
    private readonly TextBox _path = new() { Dock = DockStyle.Top, ReadOnly = true };       // a box, so it can be copied
    private readonly FastColoredTextBox _content = new() { Dock = DockStyle.Fill, ReadOnly = true, WordWrap = true };

    private readonly Func<ItemDto?> _selectedInTree;
    private CancellationTokenSource? _search;
    private Asked? _asked;
    private int? _next;
    private int _machineId;
    private Hit? _wanted;
    private int? _shownId;

    public event Action<Exception>? Error;

    public FindTab(Func<ItemDto?> selectedInTree) {
      Text = "Find";
      _selectedInTree = selectedInTree;

      // It wraps when the window is narrow.
      var menu = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(3) };
      var nameLabel = new Label { Text = "Name contains", AutoSize = true };
      foreach (Control c in new Control[] { _text, _inContent, _inNames, _inSelected, _matchCase, nameLabel, _nameContains, _find, _more }) {
        c.Anchor = AnchorStyles.Left;                         // centered on its row
        menu.Controls.Add(c);
      }

      // Sized before the splitter is placed, since a new SplitContainer is too small for it.
      var main = new SplitContainer { Size = new Size(800, 600), Orientation = Orientation.Horizontal, SplitterDistance = 240 };
      main.Dock = DockStyle.Fill;
      main.Panel1.Controls.Add(_list);
      main.Panel2.Controls.Add(_content);
      main.Panel2.Controls.Add(_path);
      Controls.Add(main);                                     // docked from the last one added to the first
      Controls.Add(_status);
      Controls.Add(menu);
      SetColumns(false);

      _find.Click += async (_, _) => await FindAsync();
      _more.Click += async (_, _) => await LoadAsync(_next ?? 1);
      _text.KeyDown += Text_KeyDown;
      _nameContains.KeyDown += Text_KeyDown;
      // The name search only looks at the name.
      _inNames.CheckedChanged += (_, _) => _inSelected.Enabled = _matchCase.Enabled = _nameContains.Enabled = !_inNames.Checked;
      _list.SelectedIndexChanged += async (_, _) => await ShowSelectedAsync();
    }

    /// <summary>Call once the database is ready.</summary>
    /// <param name="machineId">This machine. Another one's files can be found by name, but not read.</param>
    public void Start(int machineId) => _machineId = machineId;

    protected override void Dispose(bool disposing) {
      if (disposing) _search?.Cancel();
      base.Dispose(disposing);
    }

    private async void Text_KeyDown(object? sender, KeyEventArgs e) {
      if (e.KeyCode == Keys.Enter) {
        e.Handled = e.SuppressKeyPress = true;                // or it beeps
        await FindAsync();
      } else if (e.KeyCode == Keys.Down && _list.Items.Count > 0) {
        e.Handled = true;
        _list.Focus();
      }
    }

    private async Task FindAsync() {
      if (string.IsNullOrWhiteSpace(_text.Text)) return;
      var inItem = _inSelected.Checked && !_inNames.Checked ? _selectedInTree() : null;
      // These two hold everything there is to search.
      if (inItem?.ItemTypeId is (int)AItemType.OrganizationModel or (int)AItemType.MachineModel) inItem = null;
      _asked = new Asked(_text.Text, _inNames.Checked, inItem?.Id ?? 0, inItem == null ? "" : $" in {inItem.Id} {inItem.Name}",
        _nameContains.Text, _matchCase.Checked);

      _wanted = null;
      _shownId = null;                                        // read it again, it may have changed
      _list.Items.Clear();
      SetColumns(_asked.InNames);
      ShowText("", "");
      await LoadAsync(1);
    }

    private async Task LoadAsync(int start) {
      if (_asked is not { } asked) return;
      _search?.Cancel();                                      // a new search takes over from one that still runs
      var search = _search = new CancellationTokenSource();
      _more.Visible = false;
      _status.Text = "Searching...";
      try {
        var byId = start == 1 ? await FindById(asked, search.Token) : null;
        // Not on the UI thread: it goes through every file.
        var (rows, total, next, note) = await Task.Run(() => SearchAsync(asked, start, search.Token));
        if (IsDisposed || _search != search) return;

        if (byId != null) rows.Insert(0, byId);
        _list.BeginUpdate();
        _list.Items.AddRange(rows.ToArray());
        _list.EndUpdate();
        _next = next;
        _more.Visible = next != null;
        _status.Text = (total == 1 ? "1 item has" : $"{total} items have") + $" '{asked.Text}'{(asked.InNames ? " in the name" : asked.InItem)}."
          + (next == null ? "" : $" The first {next - 1} are listed.") + (note == null ? "" : " " + note);
        if (start == 1 && _list.Items.Count > 0) _list.Items[0].Selected = true;
      } catch (Exception) when (IsDisposed || _search != search) {
        // Stopped by the next search.
      } catch (Exception ex) {
        _status.Text = ex.Message;
        Error?.Invoke(ex);
      }
    }

    private static async Task<ListViewItem?> FindById(Asked asked, CancellationToken ct) {
      if (!int.TryParse(asked.Text.Trim(), out var id) || id <= 0) return null;
      var item = await AppExts.GetItemById(id, ct);
      if (item == null) return null;
      var where = item.FilePath ?? BelowItem(item.ParentId);
      return NewRow(new Hit(id, 0), asked.InNames
        ? [id.ToString(), item.Name, item.ItemTypeName, where]
        : [id.ToString(), item.Name, "", $"The item with this id, a {item.ItemTypeName}", where]);
    }

    private static async Task<(List<ListViewItem> Rows, int Total, int? Next, string? Note)> SearchAsync(Asked asked, int start, CancellationToken ct) {
      if (asked.InNames) {
        var names = await AppExts.Send(new SearchItemsQuery(asked.Text, Start: start, ForApp: true), ct);
        return (names.Items.Select(i => NewRow(new Hit(i.Id, 0),
          [i.Id.ToString(), i.Name, i.Type, i.FilePath ?? BelowItem(i.ParentId)])).ToList(), names.Total, names.Next, names.Note);
      }
      var found = await AppExts.Send(new SearchContentQuery(asked.Text, asked.InItemId, asked.NameContains, asked.MatchCase, Start: start, ForApp: true), ct);
      var rows = found.Items.SelectMany(i => i.Lines.Select(l => NewRow(new Hit(i.Id, l.Line),
        [i.Id.ToString(), i.Name, l.Line.ToString(), l.Text.Trim(), i.FilePath ?? i.Parent ?? ""]))).ToList();
      return (rows, found.Total, found.Next, found.Note);
    }

    private static string BelowItem(int? parentId) => parentId == null ? "" : $"Below item {parentId}";

    private static ListViewItem NewRow(Hit hit, string[] values) => new(values) { Tag = hit };

    private void SetColumns(bool inNames) {
      var isSame = _list.Columns.Count == (inNames ? 4 : 5);
      if (isSame) return;                                     // keeps the widths you gave them
      _list.Columns.Clear();
      _list.Columns.Add("Item", 70, HorizontalAlignment.Left);
      _list.Columns.Add("Name", 240, HorizontalAlignment.Left);
      if (inNames) {
        _list.Columns.Add("Type", 180, HorizontalAlignment.Left);
      } else {
        _list.Columns.Add("Line", 60, HorizontalAlignment.Right);
        _list.Columns.Add("Text", 480, HorizontalAlignment.Left);
      }
      _list.Columns.Add("Where", 480, HorizontalAlignment.Left);
    }

    private async Task ShowSelectedAsync() {
      if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not Hit hit) return;
      _wanted = hit;
      try {
        if (_shownId != hit.Id) {
          var path = await AppExts.GetItemPathAsync(hit.Id);
          var (text, problem) = await ReadAsync(hit.Id);
          if (IsDisposed || !ReferenceEquals(_wanted, hit)) return;      // another one was selected meanwhile
          ShowText(problem == null ? path : $"{path} - {problem}", text ?? "");
          _shownId = hit.Id;
        }
        GoTo(hit.Line);
      } catch (Exception ex) {
        if (IsDisposed || !ReferenceEquals(_wanted, hit)) return;
        _status.Text = ex.Message;
        Error?.Invoke(ex);
      }
    }

    private async Task<(string? Text, string? Problem)> ReadAsync(int id) {
      var item = await AppExts.GetItemById(id);
      if (item == null) return (null, "The item is gone.");
      if (item.ItemTypeId != (int)AItemType.RelativeFileModel || string.IsNullOrEmpty(item.FilePath)) return (item.Content, null);
      if (item.MachineId != _machineId) return (null, "The file is on another machine.");
      return await TextFileReader.ReadAsync(item.FilePath);
    }

    private void ShowText(string path, string text) {
      _path.Text = path;
      _content.ReadOnly = false;                              // the same order as Form1 uses for edContent
      // Split as the search does it, so the line numbers agree.
      _content.Text = string.Join("\n", PageBudget.SplitLines(text));
      _content.ClearUndo();
      _content.ReadOnly = true;
      if (_asked is not { InNames: false } asked || text.Length == 0) return;
      for (var n = 0; n < _content.LinesCount; n++) {
        if (_content.GetLineText(n).Contains(asked.Text, asked.Comparison)) _content[n].BackgroundBrush = FoundBrush;
      }
      _content.Invalidate();
    }

    /// <summary>Selects what was found on a line, and scrolls to it.</summary>
    private void GoTo(int line) {
      var n = Math.Clamp(line - 1, 0, Math.Max(_content.LinesCount - 1, 0));       // the file can be shorter by now
      var at = -1;
      if (line > 0 && _asked != null && _content.LinesCount > 0) at = _content.GetLineText(n).IndexOf(_asked.Text, _asked.Comparison);
      _content.Selection.Start = new Place(Math.Max(at, 0), n);
      if (at >= 0) _content.Selection.End = new Place(at + _asked!.Text.Length, n);
      _content.DoSelectionVisible();
      _content.Invalidate();
    }
  }
}
