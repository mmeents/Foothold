using Foothold.Core.Entities;
using Foothold.Core.Enums;

namespace Foothold.Core.Service {

  public sealed class ReconcileResult {
    public List<Item> Added { get; } = [];
    public List<Item> Updated { get; } = [];
    public List<Item> Archived { get; } = [];
    public List<string> Unreadable { get; } = [];
    /// <summary>Parents that lost a child to a move; their cached DTOs are stale too.</summary>
    public HashSet<int> OldParentIds { get; } = [];
  }

  /// <summary>
  /// Makes the items under a project folder match the disk. No database access: it mutates the rows
  /// it is given and returns new ones for the caller to add. Rows are matched by FilePath, then renames and
  /// moves by file times and size, so an Id survives them. The tree always mirrors the disk. File content is
  /// not read; only metadata is stored.
  /// </summary>
  public static class ProjectFolderReconciler {
    private const int FolderType = (int)AItemType.RelativeFolderModel;
    private const int FileType = (int)AItemType.RelativeFileModel;
    private const int MaxPath = 1000;       // Item.FilePath
    private const int MaxExtension = 20;    // Item.Extension

    /// <param name="folder">The ProjectFolderModel item.</param>
    /// <param name="filter">What to ignore. Rows that become ignored are archived.</param>
    /// <param name="rows">Existing folder/file items below it, archived ones included.</param>
    /// <param name="nestedRoots">Other project folders below this one. They scan themselves.</param>
    public static ReconcileResult Run(Item folder, string root, ScanFilter filter,
        IEnumerable<Item> rows, ISet<string> nestedRoots, CancellationToken ct = default) {

      var result = new ReconcileResult();
      var mine = rows.Where(r => !nestedRoots.Any(n => ScanFilter.IsUnder(r.FilePath!, n))).ToList();

      var byPath = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
      foreach (var r in mine.OrderBy(r => r.IsArchived).ThenBy(r => r.Id)) byPath.TryAdd(r.FilePath!, r);

      var maxRank = mine.GroupBy(r => Path.GetDirectoryName(r.FilePath!) ?? root, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(g => g.Key, g => g.Max(r => r.Rank), StringComparer.OrdinalIgnoreCase);

      // 1. Read the disk. Breadth first, so a folder always comes before its children.
      var found = new List<Found>();
      var queue = new Queue<string>();
      queue.Enqueue(root);
      while (queue.TryDequeue(out var dir)) {
        ct.ThrowIfCancellationRequested();
        List<FileSystemInfo> entries;
        try {
          entries = new DirectoryInfo(dir).EnumerateFileSystemInfos()
            .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        } catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) {
          result.Unreadable.Add(dir);                   // unknown is not the same as deleted
          continue;
        }
        foreach (var entry in entries) {
          var path = entry.FullName;
          var isFolder = entry is DirectoryInfo;
          if (path.Length > MaxPath || nestedRoots.Contains(path) || filter.IsSkipped(root, path, isFolder)) continue;
          found.Add(new Found(dir, entry, isFolder));
          if (isFolder && entry.LinkTarget == null) queue.Enqueue(path);  // don't follow junctions: loops
        }
      }

      // 2. Point renamed and moved entries at the row they already had, so the Id survives.
      var onDisk = found.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
      var missing = mine.Where(r => !r.IsArchived && !onDisk.Contains(r.FilePath!)
        && !result.Unreadable.Any(u => ScanFilter.IsUnder(r.FilePath!, u))).ToList();
      var unknown = found.Where(f => !byPath.TryGetValue(f.Path, out var r) || r.IsArchived).ToList();
      MatchRenames(missing, unknown, byPath);

      // 3. Apply.
      var seen = new HashSet<Item>();
      var byDir = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase) { [root] = folder };
      foreach (var f in found) {
        var isNew = !byPath.TryGetValue(f.Path, out var item);
        if (isNew) {
          var rank = maxRank.GetValueOrDefault(f.Dir) + 1;
          maxRank[f.Dir] = rank;
          item = new Item { MachineId = folder.MachineId, Rank = rank };
          byPath[f.Path] = item;
          result.Added.Add(item);
        }
        seen.Add(item!);
        Apply(item!, isNew, f.Entry, f.IsFolder, byDir[f.Dir], result);
        if (f.IsFolder) byDir[f.Path] = item!;
      }

      foreach (var r in mine) {
        if (r.IsArchived || seen.Contains(r)) continue;
        if (result.Unreadable.Any(u => ScanFilter.IsUnder(r.FilePath!, u))) continue;
        r.IsArchived = true;
        result.Archived.Add(r);
      }
      return result;
    }

    private sealed record Found(string Dir, FileSystemInfo Entry, bool IsFolder) {
      public string Path => Entry.FullName;
    }

    /// <summary>
    /// A rename or move keeps the created time, and for a file the modified time and size as well. A copy gets
    /// a new created time, so it never matches. Same name is tried first, which settles files inside a moved
    /// folder. A match must be one to one; anything ambiguous falls back to archive plus add.
    /// </summary>
    private static void MatchRenames(List<Item> missing, List<Found> unknown, Dictionary<string, Item> byPath) {
      if (missing.Count == 0 || unknown.Count == 0) return;
      foreach (var useName in new[] { true, false }) {
        var rows = missing.Where(r => r.Created != null)
          .ToLookup(r => (r.IsFolder, r.Created, r.IsFolder ? null : r.Modified, r.SizeInBytes,
            useName ? r.Name.ToUpperInvariant() : ""));
        var entries = unknown.ToLookup(f => (f.IsFolder, (DateTime?)f.Entry.CreationTimeUtc,
          f.IsFolder ? null : (DateTime?)f.Entry.LastWriteTimeUtc, f.IsFolder ? null : (long?)((FileInfo)f.Entry).Length,
          useName ? f.Entry.Name.ToUpperInvariant() : ""));

        foreach (var group in entries) {
          var match = rows[group.Key].Take(2).ToList();
          if (match.Count != 1 || group.Skip(1).Any()) continue;
          var entry = group.First();
          byPath[entry.Path] = match[0];
          missing.Remove(match[0]);
          unknown.Remove(entry);
        }
      }
    }

    private static void Apply(
        Item item, bool isNew, FileSystemInfo entry, bool isFolder, Item parent, ReconcileResult result) {

      var type = isFolder ? FolderType : FileType;
      long? size = isFolder ? null : ((FileInfo)entry).Length;
      var modified = entry.LastWriteTimeUtc;
      var moved = !isNew && (parent.Id == 0 || item.ParentId != parent.Id);

      // A folder's timestamp changes with every child, so it doesn't count as a change by itself.
      var dataChanged = item.ItemTypeId != type || item.SizeInBytes != size || (!isFolder && item.Modified != modified);
      if (!isNew && !dataChanged && !moved && !item.IsArchived
          && item.Name == entry.Name && item.FilePath == entry.FullName) return;

      if (moved && item.ParentId is int old) result.OldParentIds.Add(old);
      if (isNew || moved) item.Parent = parent;         // via the nav, so EF orders inserts and fills ParentId

      var ext = isFolder ? null : Path.GetExtension(entry.Name);
      if (string.IsNullOrEmpty(ext) || ext.Length > MaxExtension) ext = null;
      if (dataChanged || item.IsArchived || item.Extension != ext) item.Indexed = null;   // null = waiting for an indexer

      item.ItemTypeId = type;
      item.IsFolder = isFolder;
      item.IsArchived = false;
      item.Name = entry.Name;
      item.FilePath = entry.FullName;
      item.Extension = ext;
      item.SizeInBytes = size;
      item.Created = entry.CreationTimeUtc;             // refreshed, since some editors save by replacing the file
      item.Modified = modified;
      if (!isNew) result.Updated.Add(item);
    }
  }
}
