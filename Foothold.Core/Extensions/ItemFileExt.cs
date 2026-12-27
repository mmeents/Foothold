using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {
  public static class ItemFileExt {

    /// <summary>
    /// Renames a scanned file or folder and/or replaces a file's text, on disk and in its row together. The row
    /// ends up as the scanner would write it, so the scan that follows finds nothing to do. If this stops half
    /// way the disk is right and that scan repairs the row.
    /// No FileGuard here: the form is the owner's own editor. A tool that calls this for an agent has to check it.
    /// </summary>
    /// <param name="text">The new text, or null to leave the content alone.</param>
    public static async Task<Item> SaveFileItem(this FootholdDb context, int itemId, int machineId,
        string name, string? text, CancellationToken cancellationToken = default) {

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
        if (isFile) File.Move(row.FilePath, path); else Directory.Move(row.FilePath, path);
        row.Name = name;
        row.FilePath = path;
        row.Extension = isFile ? ExtensionOf(name) : null;
        row.Created = File.GetCreationTimeUtc(path);    // Windows can give a reused name its old created time
        row.Indexed = null;
        await context.SaveChangesAsync(cancellationToken);
      }

      if (text != null) {
        await TextFileWriter.WriteAsync(row.FilePath, text, cancellationToken);
        var file = new FileInfo(row.FilePath);
        row.SizeInBytes = file.Length;
        row.Created = file.CreationTimeUtc;
        row.Modified = file.LastWriteTimeUtc;
        row.Indexed = null;
        await context.SaveChangesAsync(cancellationToken);
      }
      return row;
    }

    private static string CheckName(string name) {
      if (string.IsNullOrWhiteSpace(name) || name != name.Trim() || name.EndsWith('.')
          || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        throw new ArgumentException($"'{name}' can't be used as a file or folder name.");
      return name;
    }

    // Same rule as ProjectFolderReconciler: the column holds 20 characters.
    private static string? ExtensionOf(string name) =>
      Path.GetExtension(name) is { Length: > 0 and <= 20 } ext ? ext : null;
  }
}
