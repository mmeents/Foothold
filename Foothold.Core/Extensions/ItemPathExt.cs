using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {

  /// <summary>Keeps the FilePath of items that live in the database in step with their names.</summary>
  public static class ItemPathExt {

    /// <summary>The path for a new item under a parent, or null when its type doesn't have one.</summary>
    internal static string? NewPath(AItemType type, string name, string? parentPath) {
      if (string.IsNullOrWhiteSpace(parentPath) || !AItemTypeExtensions.GetParentFileFolderDependTypes().Contains(type)) return null;
      return Path.Combine(parentPath, Clean(name) + (type == AItemType.TeamMemberModel ? ".json" : ""));
    }

    /// <summary>
    /// The path after a rename. It only follows when it ended in the old name: the machine's path doesn't, and a
    /// project folder's or a test suite's is where the files really are.
    /// </summary>
    internal static string? PathAfterRename(this Item row, string name) {
      if (string.IsNullOrWhiteSpace(row.FilePath) || row.ItemTypeId is (int)AItemType.ProjectFolderModel or (int)AItemType.TestSuiteModel)
        return row.FilePath;
      var folder = Path.GetDirectoryName(row.FilePath);
      if (folder == null) return row.FilePath;
      var last = Path.GetFileName(row.FilePath);
      foreach (var ending in new[] { "", ".json" }) {
        if (last.Equals(Clean(row.Name) + ending, StringComparison.OrdinalIgnoreCase)
            || last.Equals(row.Name.UrlSafe() + ending, StringComparison.OrdinalIgnoreCase))
          return Path.Combine(folder, Clean(name) + ending);
      }
      return row.FilePath;
    }

    /// <summary>
    /// The path under a new parent. It only follows when it was in the old parent's folder, and a project folder's
    /// is where the files really are.
    /// </summary>
    internal static string? PathAfterMove(this Item row, string? oldParentPath, string? newParentPath) {
      if (string.IsNullOrWhiteSpace(row.FilePath) || string.IsNullOrWhiteSpace(oldParentPath) || string.IsNullOrWhiteSpace(newParentPath)
          || row.ItemTypeId == (int)AItemType.ProjectFolderModel) return row.FilePath;
      var isInside = string.Equals(Path.GetDirectoryName(row.FilePath), Path.TrimEndingDirectorySeparator(oldParentPath),
        StringComparison.OrdinalIgnoreCase);
      return isInside ? Path.Combine(newParentPath, Path.GetFileName(row.FilePath)) : row.FilePath;
    }

    /// <summary>
    /// Moves the paths of everything below an item. Goes by parent, not by path, and stops at project folders:
    /// what is in those is where the disk says it is. The caller saves.
    /// </summary>
    internal static async Task MovePathsBelow(this FootholdDb context, int itemId, string oldPath, string newPath,
        CancellationToken cancellationToken) {

      var prefix = ScanFilter.AsPrefix(oldPath);
      var parents = new List<int> { itemId };
      while (parents.Count > 0) {
        var level = parents;
        var children = await context.Items
          .Where(i => i.ParentId != null && level.Contains(i.ParentId.Value)
            && i.ItemTypeId != (int)AItemType.ProjectFolderModel
            && i.ItemTypeId != (int)AItemType.RelativeFolderModel && i.ItemTypeId != (int)AItemType.RelativeFileModel)
          .ToListAsync(cancellationToken);
        foreach (var child in children) {
          if (child.FilePath?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true)
            child.FilePath = Path.Combine(newPath, child.FilePath[prefix.Length..]);
        }
        parents = children.Select(c => c.Id).ToList();
      }
    }

    private static string Clean(string name) {
      var clean = string.Join("_", name.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
      return clean.Length == 0 ? "_" : clean;
    }
  }
}
