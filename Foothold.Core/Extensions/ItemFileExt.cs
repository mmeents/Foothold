using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {
  public static class ItemFileExt {

    /// <summary>
    /// Renames a scanned file or folder and/or replaces a file's text, on disk and in its row together. The row
    /// ends up as the scanner would write it, so the scan that follows finds nothing to do. If this stops half
    /// way the disk is right and that scan repairs the row.
    /// No FileGuard check on the save: the form is the owner's own editor. A tool that calls this for an agent has
    /// to check it. The ChangeLog does ask FileGuard, and logs a protected file without its text.
    /// </summary>
    /// <param name="text">The new text, or null to leave the content alone.</param>
    public static async Task<Item> SaveFileItem(this FootholdDb context, int itemId, int machineId, int sessionId,
        string name, string? text, int commandId = ChangeLogExt.FromApp, CancellationToken cancellationToken = default) {

      var row = await context.Items.FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {itemId} not found.");
      var isFile = row.ItemTypeId == (int)AItemType.RelativeFileModel;
      if (!isFile && row.ItemTypeId != (int)AItemType.RelativeFolderModel)
        throw new InvalidOperationException($"Item {itemId} is not a file or folder.");
      if (row.MachineId != machineId || string.IsNullOrWhiteSpace(row.FilePath))
        throw new InvalidOperationException($"Item {itemId} is not on this machine.");
      if (text != null && !isFile) throw new InvalidOperationException("A folder has no text to save.");

      // Rename first and save it. The scanner matches a rename by times and size, so if one ran after the text
      // was written but before the row had the new path, it would archive this item and add another.
      if (name != row.Name) {
        var path = Path.Combine(Path.GetDirectoryName(row.FilePath)!, CheckName(name));
        // Held until the commit, so a scan can't see the new name on disk before the rows have it.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockScans(machineId, cancellationToken);
        if (isFile) {
          File.Move(row.FilePath, path);
        } else {
          Directory.Move(row.FilePath, path);
          await context.MoveFilePathsBelow(machineId, row.FilePath, path, cancellationToken);
        }
        // Logged after the move, with the row: a move often fails because the name is taken, and it loses no text.
        context.AddChange(row.Id, sessionId, commandId, ChangeLogExt.Name, row.Name, name);
        row.Name = name;
        row.FilePath = path;
        row.Extension = isFile ? ExtensionOf(name) : null;
        row.Created = File.GetCreationTimeUtc(path);    // Windows can give a reused name its old created time
        row.Indexed = null;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
      }

      if (text != null) {
        var page = new ItemPageDto { MachineId = row.MachineId, FilePath = row.FilePath };
        var secret = await context.WhyFileBlocked(page, machineId, cancellationToken) != null;
        await TextFileWriter.WriteAsync(row.FilePath, text, async (before, after) => {
          context.AddChange(row.Id, sessionId, commandId, ChangeLogExt.Content, before, after, secret);
          await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        var file = new FileInfo(row.FilePath);
        row.SizeInBytes = file.Length;
        row.Created = file.CreationTimeUtc;
        row.Modified = file.LastWriteTimeUtc;
        row.Indexed = null;
        await context.SaveChangesAsync(cancellationToken);
      }
      return row;
    }

    /// <summary>
    /// After a folder was renamed or moved on disk: what is below it moved too. Without this an agent couldn't open
    /// those files until the next scan. The caller saves.
    /// </summary>
    internal static async Task MoveFilePathsBelow(this FootholdDb context, int machineId, string oldPath, string newPath,
        CancellationToken cancellationToken) {

      var prefix = ScanFilter.AsPrefix(oldPath);
      var below = await context.Items
        .Where(i => i.MachineId == machineId && i.FilePath != null && i.FilePath.StartsWith(prefix)
          && (i.ItemTypeId == (int)AItemType.RelativeFileModel || i.ItemTypeId == (int)AItemType.RelativeFolderModel
            || i.ItemTypeId == (int)AItemType.ProjectFolderModel || i.ItemTypeId == (int)AItemType.TestSuiteModel))
        .ToListAsync(cancellationToken);
      foreach (var item in below) item.FilePath = Path.Combine(newPath, item.FilePath![prefix.Length..]);
    }

    internal static string CheckName(string name) {
      if (string.IsNullOrWhiteSpace(name) || name != name.Trim() || name.EndsWith('.')
          || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        throw new ArgumentException($"'{name}' can't be used as a file or folder name.");
      return name;
    }

    // Same rule as ProjectFolderReconciler: the column holds 20 characters.
    internal static string? ExtensionOf(string name) =>
      Path.GetExtension(name) is { Length: > 0 and <= 20 } ext ? ext : null;
  }
}
