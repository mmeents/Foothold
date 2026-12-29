using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using FootholdApp.Extensions;
using FootholdApp.Models;

namespace FootholdApp.Components {

  /// <summary>
  /// Dragging items to another parent in the tree. ItemRulesExt says what goes where, and MoveItemCommand checks it
  /// again and does the work, on disk too for files and folders. Holding still over a closed node opens it, and near
  /// the top or bottom edge the tree scrolls.
  /// </summary>
  public sealed class ItemDragDrop {
    private const string Title = "Move";
    private const int HoverMs = 700;
    private const int ScrollMs = 80;

    private readonly TreeView _tv;
    private readonly ItemTreeSync _tree;
    private readonly Action<string> _log;
    private readonly Func<bool> _hasEdits;
    private ItemNode? _dragged;        // only set during a drag that started in this tree
    private ItemNode? _marked;
    private TreeNode? _hovered;
    private long _hoveredSince;
    private long _scrolledAt;

    public ItemDragDrop(TreeView tv, ItemTreeSync tree, Action<string> log, Func<bool> hasEdits) {
      _tv = tv;
      _tree = tree;
      _log = log;
      _hasEdits = hasEdits;
      _tv.AllowDrop = true;
      _tv.ItemDrag += Tv_ItemDrag;
      _tv.DragOver += Tv_DragOver;
      _tv.DragLeave += (_, _) => Mark(null);
      _tv.DragDrop += Tv_DragDrop;
    }

    private void Tv_ItemDrag(object? sender, ItemDragEventArgs e) {
      if (e.Button != MouseButtons.Left || e.Item is not ItemNode { Item: not null } node) return;
      if (!TypeOf(node).CanBeMoved(ParentTypeOf(node))) return;
      _dragged = node;
      _hovered = null;
      try {
        // A format of its own, so the text editors don't take it for text. The node itself stays in _dragged.
        _tv.DoDragDrop(new DataObject("FootholdItemId", node.Item!.Id.ToString()), DragDropEffects.Move);   // returns after the drop
      } finally {
        _dragged = null;
        Mark(null);
      }
    }

    private void Tv_DragOver(object? sender, DragEventArgs e) {
      e.Effect = DragDropEffects.None;
      if (_dragged == null) return;
      var point = _tv.PointToClient(new Point(e.X, e.Y));
      var over = _tv.GetNodeAt(point);
      Scroll(over, point);
      Hover(over);
      var target = over as ItemNode;
      var fits = CanDrop(_dragged, target);
      Mark(fits ? target : null);
      if (fits) e.Effect = DragDropEffects.Move;
    }

    private void Tv_DragDrop(object? sender, DragEventArgs e) {
      var node = _dragged;
      var target = _tv.GetNodeAt(_tv.PointToClient(new Point(e.X, e.Y))) as ItemNode;
      Mark(null);
      if (node == null || target == null || !CanDrop(node, target)) return;
      _tv.BeginInvoke(() => { _ = MoveAsync(node, target); });     // after the drag has ended, because it can ask something
    }

    private async Task MoveAsync(ItemNode node, ItemNode target) {
      if (node.Item is not { } item || target.Item is not { } to) return;
      try {
        // The moved node is a new one in the tree, so edits on it or below it would be lost.
        if (_hasEdits()) {
          MessageBox.Show(_tv.FindForm(), "Update or abort your edits first.", Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
          return;
        }
        if (TypeOf(node) == AItemType.RelativeFolderModel) {
          var answer = MessageBox.Show(_tv.FindForm(), $"Move this folder and everything in it?\n\n{item.FilePath}\n\nto {to.FilePath}", Title,
            MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
          if (answer != DialogResult.OK) return;
        }
        var moved = await AppExts.Send(new MoveItemCommand(item.Id, to.Id));
        _log($"Moved {item.Id} {item.Name} to {to.Id} {to.Name}.");

        await _tree.RefreshItemsAsync(new[] { moved.OldParentId, moved.ParentId });
        if (target.TreeView == null) return;
        await _tree.ExpandAsync(target);
        if (_tree.FindChild(target, moved.Id) is { } child) _tv.SelectedNode = child;
      } catch (Exception ex) {
        _log($"{Title} failed for item {item.Id}: {ex.Message}");
        MessageBox.Show(_tv.FindForm(), ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
      }
    }

    #region Which targets
    private static bool CanDrop(ItemNode node, ItemNode? target) {
      if (node.Item == null || target?.Item == null || ReferenceEquals(node.Parent, target)) return false;
      var targetType = TypeOf(target);
      if (!TypeOf(node).MoveTargets().Contains(targetType)) return false;
      for (TreeNode? n = target; n != null; n = n.Parent) if (ReferenceEquals(n, node)) return false;
      return targetType switch {
        AItemType.OrganizationModel => true,
        AItemType.MachineModel => target.Item.Id == node.Item.MachineId,
        _ => target.Item.MachineId == node.Item.MachineId
      };
    }

    private static AItemType TypeOf(ItemNode node) => (AItemType)node.Item!.ItemTypeId;

    private static AItemType? ParentTypeOf(ItemNode node) => (AItemType?)(node.Parent as ItemNode)?.Item?.ItemTypeId;
    #endregion

    #region While dragging
    // Not by selecting it: that would load every item on the way.
    private void Mark(ItemNode? node) {
      if (ReferenceEquals(node, _marked)) return;
      if (_marked != null) {
        _marked.BackColor = Color.Empty;
        _marked.ForeColor = Color.Empty;
      }
      _marked = node;
      if (node == null) return;
      node.BackColor = SystemColors.Highlight;
      node.ForeColor = SystemColors.HighlightText;
    }

    // DragOver keeps coming while the mouse is still, so neither of these needs a timer.
    private void Hover(TreeNode? over) {
      var now = Environment.TickCount64;
      if (!ReferenceEquals(over, _hovered)) {
        _hovered = over;
        _hoveredSince = now;
      } else if (over is { IsExpanded: false } && over.Nodes.Count > 0 && now - _hoveredSince > HoverMs) {
        _hoveredSince = now;
        over.Expand();
      }
    }

    private void Scroll(TreeNode? over, Point point) {
      var now = Environment.TickCount64;
      if (over == null || now - _scrolledAt < ScrollMs) return;
      var next = point.Y < _tv.ItemHeight ? over.PrevVisibleNode
        : point.Y > _tv.ClientSize.Height - _tv.ItemHeight ? over.NextVisibleNode : null;
      if (next == null) return;
      _scrolledAt = now;
      next.EnsureVisible();
    }
    #endregion
  }
}
