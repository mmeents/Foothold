using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Models;
using Foothold.Core.Service;
using FootholdApp.Components;
using FootholdApp.Extensions;
using FootholdApp.Models;
using FootholdApp.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace FootholdApp {
  public partial class Form1 : Form {
    private readonly IServiceScopeFactory _ssf;
    private readonly TreeRefreshQueue _refreshQueue;
    private Dictionary<int, ItemTypeDto> _itemTypeCache = new Dictionary<int, ItemTypeDto>();
    private ItemTreeSync _tree = null!;
    public Form1(IServiceScopeFactory serviceScopeFactory, TreeRefreshQueue refreshQueue) {
      InitializeComponent();
      _ssf = serviceScopeFactory;
      _refreshQueue = refreshQueue;
      using var scope = _ssf.CreateScope();
      AppExts.Initialize(scope.ServiceProvider);
      CoreExts.Initialize(scope.ServiceProvider);
      _tree = new ItemTreeSync(tvKb, LoadRootRowAsync, LoadChildRowsAsync);
      _tree.SelectedItemRefreshed += Tree_SelectedItemRefreshed;
      _tree.SelectedNodeReplaced += Tree_SelectedNodeReplaced;
      _tree.Error += ex => DoLogMessage("Tree: " + ex.Message);
      SetupForm();
    }

    private int _orgId = 0;
    private int _machineId = 0;
    private int _sessionId = 0;
    private async void Form1_Shown(object sender, EventArgs e) {

      var session = await AppExts.GetAppSessionAsync();
      _orgId = session?.OrgId ?? 0;
      _machineId = session?.MachineId ?? 0;
      _sessionId = session?.SessionId ?? 0;

      Text = Cx.AppName + " - v" + Cx.AppVersion +
        $" on {_machineId} {Environment.MachineName} PId: {Environment.ProcessId} SId: {_sessionId}";
      DoLogMessage($"Log Active");
      tLog.Enabled = true;
      await LoadItemTypesCache();
      await _tree.InitializeAsync();
      _changesTab.Start();
      _linesTab.Start();
      _findTab.Start(_machineId);
      _logViewer.Start();
    }


    private void Form1_FormClosing(object sender, FormClosingEventArgs e) {
      if (_linesTab.IsWorking && e.CloseReason == CloseReason.UserClosing) {
        var answer = MessageBox.Show("A line is working on a todo. Stop it and close? That todo is the first one next time.", "Lines",
          MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.OK) { e.Cancel = true; return; }
      }
      _linesTab.StopAll();
      if (tLog.Enabled) tLog.Stop();
    }


    private void SetupForm() {
      // this.Icon = Properties.Resources.FootholdIcon;
      edLog.Text = $"";
      btnAbortItem.Visible = false;
      btnUpdateItem.Visible = false;
      edContent.Text = "";
      edFilePath.Text = "";
      edItemName.Text = "";
      edItemName.TextChanged += (_, _) => MarkDirty();
      edFilePath.TextChanged += (_, _) => MarkDirty();
      edItemRank.ValueChanged += (_, _) => MarkDirty();
      edItemType.SelectedValueChanged += (_, _) => MarkDirty();
      edContent.TextChanged += (_, _) => MarkDirty();
      tsBtnDismiss_Click(this, EventArgs.Empty);
      _itemPropertiesTab = new PropertiesTab(_ssf);
      _itemPropertiesTab.OnPostEvent += PropertiesTab_OnPostEvent;
      tcItem.TabPages.Add(_itemPropertiesTab);
      _changesTab.Error += ex => DoLogMessage("Changes: " + ex.Message);
      tcRoot.TabPages.Add(_changesTab);
      _linesTab = new LinesTab(_ssf, DoLogMessage);
      tcRoot.TabPages.Add(_linesTab);
      _findTab = new FindTab(() => _selectedNode?.Item);
      _findTab.Error += ex => DoLogMessage("Find: " + ex.Message);
      tcRoot.TabPages.Add(_findTab);
      _changesTab.ItemsChanged += (ids, isRenamed) => _ = isRenamed ? _tree.RefreshAsync() : _tree.RefreshItemsAsync(ids);
      _logViewer.Error += ex => DoLogMessage("Log viewer: " + ex.Message);
      tpLogViewer.Controls.Add(_logViewer);
      _ = new ItemMenu(tvKb, _tree, DoLogMessage);     // the tree keeps it alive through its events
      _ = new ItemDragDrop(tvKb, _tree, DoLogMessage, () => HasEdits);
      _htmlView = new ItemHtmlView(wvContent, tcItem, tpHtml, tvKb, _tree, () => edContent.Text, DoLogMessage);
    }

    private async Task LoadItemTypesCache() {
      try {
        _itemTypeCache = await AppExts.GetAllTypes();
        edItemType.DataSource = _itemTypeCache.Values.ToList();
        edItemType.DisplayMember = "Name";
        edItemType.ValueMember = "Id";
      } catch (Exception ex) {
        MessageBox.Show($"An error occurred while loading project types: {ex.Message}",
          "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
      }
    }


    #region Error Display
    private readonly ConcurrentQueue<string> _logQueue = new();

    private void DoLogMessage(string message) {
      _logQueue.Enqueue($"[{DateTime.UtcNow:HH:mm:ss}] {message}");
    }

    private void tLog_Tick(object sender, EventArgs e) {
      _ = AutoRefreshTreeAsync();             // ItemTreeSync catches its own exceptions

      if (_logQueue.IsEmpty) return;

      var batch = new List<string>();
      while (_logQueue.TryDequeue(out var l)) batch.Add(l);

      var sb = new StringBuilder(Cx.MaxLogChars + 256);
      for (int i = batch.Count - 1; i >= 0; i--) sb.AppendLine(batch[i]);  // newest first
      sb.Append(edLog.Text);
      if (sb.Length > Cx.MaxLogChars) sb.Length = Cx.MaxLogChars;
      edLog.Text = sb.ToString();
    }
    private async void btnRefreshTree1_Click(object sender, EventArgs e) {
      await _tree.ReloadAsync(_selectedNode);
    }
    private void tsBtnDismiss_Click(object sender, EventArgs e) {  // hide error panel
      scLogRoot.Panel2Collapsed = true;
      pnlTreeBottomMenu.Visible = true;
    }
    private void btnShowErrors_Click(object sender, EventArgs e) {  // show error panel
      scLogRoot.Panel2Collapsed = false;
      pnlTreeBottomMenu.Visible = false;
    }
    #endregion

    #region Tree data (still one GetItemById per child; step 2 swaps this for one children query)

    private bool IsVisibleType(int? itemTypeId) { return true; }

    // Archived children come back in the projection, so skip them or a folder emptied on disk keeps its expander.
    private bool HasVisibleChildren(ItemDto item) => item.Children.Any(r => !r.IsArchived && IsVisibleType(r.ItemTypeId));

    private async Task<ChildRow?> LoadRootRowAsync(bool fresh) {
      var root = await AppExts.GetItemById(_orgId);
      return root == null ? null : new ChildRow(root, HasVisibleChildren(root));
    }

    private async Task<IReadOnlyList<ChildRow>> LoadChildRowsAsync(int parentItemId) {
      var parent = await AppExts.GetItemById(parentItemId);
      if (parent == null) return Array.Empty<ChildRow>();
      if (parent.Children.Count == 0) return Array.Empty<ChildRow>();
      var ids = parent.Children.Select(r => r.Id).Distinct().ToList();
      var kids = await AppExts.GetItemsByIds(ids);
      var byId = kids.ToDictionary(i => i.Id);
      var rows = new List<ChildRow>(parent.Children.Count);
      foreach (var rel in parent.Children.OrderBy(r => r.ItemTypeId).ThenBy(r => r.Rank)) {
        if (!byId.TryGetValue(rel.Id, out var item)) continue;
        if (item.IsArchived == true || !IsVisibleType(item.ItemTypeId)) continue;
        rows.Add(new ChildRow(item, HasVisibleChildren(item)));
      }
      return rows;
    }

    #endregion

    #region Tree View Loading and Events      
    private bool _ItemTabDirty = false;
    private ItemNode? _selectedNode = null;
    private ItemDto? _CurrentItemBackup = null;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ItemTabDirty {
      get { return _ItemTabDirty; }
      set {
        _ItemTabDirty = value;
        if (!_inSetupTpItems) {
          btnAbortItem.Visible = value;
          btnUpdateItem.Visible = value;
        }
      }
    }

    private bool _autoRefreshing = false;

    // Runs on the timer, so on the UI thread. Changes that arrive during a refresh wait for the next tick.
    private async Task AutoRefreshTreeAsync() {
      if (_autoRefreshing) return;
      var parentIds = _refreshQueue.Drain();
      if (parentIds.Count == 0) return;
      _autoRefreshing = true;
      try {
        await _tree.RefreshItemsAsync(parentIds);
      } finally {
        _autoRefreshing = false;
      }
    }

    private void TvKb_BeforeExpand(object sender, TreeViewCancelEventArgs e) => _tree.OnBeforeExpand(e);

    // Guard against losing edits by clicking away.
    private void tvKb_BeforeSelect(object? sender, TreeViewCancelEventArgs e) {
      if (_tree.IsReconciling || !HasEdits || e.Node == null || ReferenceEquals(e.Node, _selectedNode)) return;
      var name = _selectedNode?.Item?.Name ?? "the current item";
      var answer = MessageBox.Show($"Save changes to '{name}' before moving on?", "Unsaved changes",
        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
      if (answer == DialogResult.Cancel) { e.Cancel = true; return; }
      if (answer == DialogResult.No) { DropEdits(); return; }
      e.Cancel = true;
      _ = SaveThenSelectAsync(e.Node);   // save is async; select is inside.
    }

    private async Task SaveThenSelectAsync(TreeNode target) {
      try {
        if (ItemTabDirty) await UpdateItemAsync();
        if (_itemPropertiesTab.IsEditing && !await _itemPropertiesTab.SaveAsync()) return;
        if (target.TreeView != null) tvKb.SelectedNode = target;
      } catch (Exception ex) {
        DoLogMessage("Failed to update item - error:" + ex.Message);
        MessageBox.Show($"Error updating item: {ex.Message}", "Update Failed");
      }
    }

    private ChildRow? _pendingFresh;
    private void Tree_SelectedItemRefreshed(ItemNode node, ChildRow fresh) {
      // Same content: keep the instance the detail pane is bound to. Swapping it would orphan the bindings.
      if (node.Item != null && SameContent(node.Item, fresh.Item)) {
        _htmlView.Refresh();                     // a survey's page also counts what is below it
        return;
      }
      if (HasEdits) {
        _pendingFresh = fresh;
        DoLogMessage($"Item {fresh.Item.Id} changed elsewhere while you were editing. Update overwrites it; Abort takes the new version.");
        return;
      }
      _tree.AcceptFresh(node, fresh);
      RebindSelected();
    }

    private void Tree_SelectedNodeReplaced(ItemNode? replacement) {
      if (ItemTabDirty) DoLogMessage("The item being edited was removed from the tree; unsaved edits were dropped.");
      _pendingFresh = null;
      ItemTabDirty = false;
      tvKb_AfterSelect(this, new TreeViewEventArgs(replacement));
    }

    private void RebindSelected() => tvKb_AfterSelect(this, new TreeViewEventArgs(_selectedNode));

    private static bool SameContent(ItemDto a, ItemDto b) {
      if (a.Name != b.Name || a.Content != b.Content || a.ItemTypeId != b.ItemTypeId) return false;
      // How an edited or moved file shows up, since its text is not in Content.
      if (a.FilePath != b.FilePath || a.SizeInBytes != b.SizeInBytes || a.Modified != b.Modified) return false;
      var pa = a.Properties?.Select(p => (p.Name, p.Value)).OrderBy(p => p.Name).ToList() ?? [];
      var pb = b.Properties?.Select(p => (p.Name, p.Value)).OrderBy(p => p.Name).ToList() ?? [];
      return pa.SequenceEqual(pb);
    }

    private async Task UpdateItemAsync() {
      if (_selectedNode?.Item == null) return;
      var item = _selectedNode.Item;
      if (IsScanned(item)) {
        var text = edContent.Text;
        var textChanged = _shownText != null && text != _shownText;
        var fileText = textChanged ? TabKeeper.Restore(_fileText, _shownText!, text) : null;
        await AppExts.SaveScannedItemAsync(item, _machineId, fileText);
        if (fileText != null) (_fileText, _shownText) = (fileText, text);
      } else {
        await AppExts.UpdateItemAsync(item);
      }
      _inSetupTpItems = true;
      foreach (Binding b in edFilePath.DataBindings) b.ReadValue();   // the path follows a rename
      foreach (Binding b in edItemRank.DataBindings) b.ReadValue();   // the rank follows a change
      _inSetupTpItems = false;
      _CurrentItemBackup = item.Clone();
      ItemTabDirty = false;
      _pendingFresh = null;
      _htmlView.Refresh();
      await _tree.ReloadAsync(_selectedNode);
    }

    private void tvKb_AfterSelect(object sender, TreeViewEventArgs e) {
      if (_tree.IsReconciling) return;
      if (!ReferenceEquals(e.Node, _selectedNode)) _pendingFresh = null;
      if (e.Node is not ItemNode) {
        _selectedNode = null;
        return;
      }
      _selectedNode = e.Node as ItemNode;
      var itemId = _selectedNode?.Item?.Id;
      var item = _selectedNode?.Item;
      if (itemId.HasValue && _selectedNode != null && item != null) {
        SetupTpItems();
        SetupPropertiesTabForItem(item);
      }
    }
    #endregion

    #region Properties Tab
    private const int PropertyLabelRight = 130;
    private PropertiesTab _itemPropertiesTab = null!;
    private readonly ChangesTab _changesTab = new();
    private LinesTab _linesTab = null!;
    private FindTab _findTab = null!;
    private readonly LogViewer _logViewer = new();
    private ItemHtmlView _htmlView = null!;
    private bool HasEdits => ItemTabDirty || _itemPropertiesTab.IsEditing;

    private void SetupPropertiesTabForItem(ItemDto item) {
      var props = item.Properties.ToList();
      foreach (var prop in props) prop.Item = item;      // the tab's title reads the name from here
      _itemPropertiesTab.ItemProps = props;
      _itemPropertiesTab.SetLabelRight(PropertyLabelRight);
    }

    private async void PropertiesTab_OnPostEvent() {
      if (_selectedNode?.Item == null || ItemTabDirty) return;
      _pendingFresh = null;
      await _tree.RefreshItemAsync(_selectedNode.Item.Id);   // catches its own exceptions
    }
    #endregion

    #region tcItem Details Tab
    private void tpItem_Resize(object sender, EventArgs e) {
      lbSelectedDetails.Width = tpItem.Width - 12;
      tcItem.Height = tpItem.Height - edItemType.Top - edItemType.Height - 12;
    }

    private bool _inSetupTpItems = false;
    private string? _shownText = null;     // a file's text as the editor holds it after loading; null = not editable
    private string _fileText = "";         // the same text as it is in the file, with its tabs

    // Its name, path and text come from the disk rather than the database.
    private static bool IsScanned(ItemDto item) => !string.IsNullOrEmpty(item.FilePath)
      && item.ItemTypeId is (int)AItemType.RelativeFileModel or (int)AItemType.RelativeFolderModel;

    private void MarkDirty() {
      if (!_inSetupTpItems && _selectedNode?.Item != null) ItemTabDirty = true;
    }

    private void SetupTpItems() {
      if (_selectedNode?.Item == null) return;
      _inSetupTpItems = true;
      var item = _selectedNode.Item;
      var parentItem = (_selectedNode.Parent as ItemNode)?.Item;
      var parentText = parentItem == null ? "" : $"Parent {parentItem.AsNameString()}; ";
      lbSelectedDetails.Text = $"{parentText}Item {item.AsNameString()}";
      _CurrentItemBackup = item.Clone();

      edItemType.DataBindings.Clear();
      edItemType.DataBindings.Add("SelectedValue", item, "ItemTypeId", true, DataSourceUpdateMode.OnPropertyChanged);
      edItemName.DataBindings.Clear();
      edItemName.DataBindings.Add("Text", item, "Name", true, DataSourceUpdateMode.OnPropertyChanged);
      edFilePath.DataBindings.Clear();
      edFilePath.DataBindings.Add("Text", item, "FilePath", true, DataSourceUpdateMode.OnPropertyChanged);
      edItemRank.DataBindings.Clear();
      edItemRank.DataBindings.Add("Value", item, "Rank", true, DataSourceUpdateMode.OnPropertyChanged);

      var scanned = IsScanned(item);
      edItemType.Enabled = !scanned;
      edFilePath.ReadOnly = scanned;         // follows the name
      edItemName.ReadOnly = scanned && item.MachineId != _machineId;
      edItemRank.ReadOnly = false;

      _shownText = null;
      edContent.DataBindings.Clear();
      edContent.ReadOnly = false;
      if (scanned) {
        edContent.Text = "";
        edContent.ReadOnly = true;
        if (item.ItemTypeId == (int)AItemType.RelativeFileModel) _ = ShowFileAsync(item);
      } else {
        edContent.DataBindings.Add("Text", item, "Content", true, DataSourceUpdateMode.OnPropertyChanged);
      }
      // A file's page waits for its text, in ShowFileAsync.
      if (item.ItemTypeId != (int)AItemType.RelativeFileModel || !scanned) _htmlView.Show(_selectedNode, null, true);
      edContent.ClearUndo();                 // or Ctrl+Z brings back the previous item's text

      _inSetupTpItems = false;
      ItemTabDirty = false;
    }

    // Not bound to Item.Content: that would save the text to the database. UpdateItemAsync writes it to the file.
    private async Task ShowFileAsync(ItemDto item) {
      try {
        string? text = null;
        string? problem = "The file is on another machine.";
        if (item.MachineId == _machineId) (text, problem) = await TextFileReader.ReadAsync(item.FilePath!);
        if (!ReferenceEquals(_selectedNode?.Item, item)) return;     // another item was selected meanwhile

        _inSetupTpItems = true;
        edContent.ReadOnly = false;
        edContent.Text = text ?? "";
        edContent.ClearUndo();
        if (text != null) {
          // The editor turns tabs into spaces on load, and TabKeeper puts them back on saving. It can't undo anything
          // else, and saving that would change lines nobody touched.
          var shown = edContent.Text;
          if (TabKeeper.Fits(text, shown)) (_fileText, _shownText) = (text, shown);
          else problem = "Read only: the editor changed more than the tabs on loading.";
        }
        edContent.ReadOnly = _shownText == null;
        _htmlView.Show(_selectedNode!, text == null ? problem : null, item.MachineId == _machineId);
        if (problem != null) lbSelectedDetails.Text += $" - {problem}";
      } catch (Exception ex) {
        DoLogMessage($"Could not show {item.FilePath}: {ex.Message}");
        if (_selectedNode != null && ReferenceEquals(_selectedNode.Item, item)) _htmlView.Show(_selectedNode, ex.Message, false);
      } finally {
        _inSetupTpItems = false;
      }
    }

    private async void btnUpdateItem_Click(object sender, EventArgs e) {
      try {
        await UpdateItemAsync();
      } catch (Exception ex) {
        DoLogMessage("Failed to update item - error:" + ex.Message);
        MessageBox.Show($"Error updating item: {ex.Message}", "Update Failed");
      }
    }

    private void btnAbortItem_Click(object sender, EventArgs e) {
      if (_selectedNode?.Item == null) return;
      DropEdits();
      RebindSelected();
    }

    // The controls write straight into Item, so dropping an edit means putting the old values back.
    private void DropEdits() {
      if (_selectedNode?.Item == null) return;
      if (_pendingFresh != null) {               // something newer arrived during the edit: take it
        _tree.AcceptFresh(_selectedNode, _pendingFresh);
        _pendingFresh = null;
      } else if (_CurrentItemBackup != null) {
        _selectedNode.Item.Name = _CurrentItemBackup.Name;
        _selectedNode.Item.Content = _CurrentItemBackup.Content;
        _selectedNode.Item.FilePath = _CurrentItemBackup.FilePath;
        _selectedNode.Item.ItemTypeId = _CurrentItemBackup.ItemTypeId;
      }
      ItemTabDirty = false;
    }
    #endregion

    #region Settings Tab
    private void lbGrokLaunch_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
      LaunchFolderExt.LaunchFolder(true, AppPathExt.GrokWorkingPath);     
    }

    private void lbClaudeLaunch_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
      // Open the folder containing the Claude executable settings.  Claude should be configured in your path. 
      LaunchFolderExt.LaunchFolder(true, AppPathExt.ClaudeWorkingPath);      
    }

    private void btnBrowse_Click(object sender, EventArgs e) {
      LaunchFolderExt.LaunchFolder(_selectedNode?.Item?.ItemTypeId.IsAParentFolder() ?? false, edFilePath.Text);
    }

    #endregion


  }
}
