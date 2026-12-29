using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Foothold.Core.Extensions {

  /// <summary>Makes files and folders on disk together with their rows, for the tools.</summary>
  public static class ItemAddExt {

    /// <summary>
    /// Adds one file or folder. The row is what the scanner would have written, so the app's scan that follows
    /// finds nothing to do, and the agent has the id at once whether the app is running or not.
    /// If the database refuses, the new file is removed again.
    /// </summary>
    /// <param name="text">The file's text, or null to make a folder.</param>
    public static async Task<AddedItemDto> AddOnDisk(this FootholdDb context, int parentId, IAppSessionService session, ACmd cmd,
        string? name, string? text, CancellationToken cancellationToken = default) {

      var parent = await context.Items.AsNoTracking()
        .Where(i => i.Id == parentId && !i.IsArchived)
        .Select(i => new ItemPageDto {
          Id = i.Id,
          Name = i.Name,
          TypeId = i.ItemTypeId,
          Type = i.ItemType.Name,
          MachineId = i.MachineId,
          MachineName = i.Machine == null ? null : i.Machine.Name,
          FilePath = i.FilePath
        })
        .FirstOrDefaultAsync(cancellationToken)
        ?? throw new InvalidOperationException($"Item {parentId} was not found.");
      if (parent.TypeId is not ((int)AItemType.ProjectFolderModel or (int)AItemType.RelativeFolderModel))
        throw new InvalidOperationException($"Item {parentId} is a {parent.Type}. Files and folders go in a project folder or a folder inside one.");
      if (string.IsNullOrWhiteSpace(parent.FilePath)) throw new InvalidOperationException($"Item {parentId} has no file path.");

      name = ItemFileExt.CheckName(name ?? "");
      var path = Path.Combine(parent.FilePath, name);
      var isFolder = text == null;
      var target = new ItemPageDto { MachineId = parent.MachineId, MachineName = parent.MachineName, FilePath = path };
      var blocked = await context.WhyFileBlocked(target, session.MachineId, cancellationToken);
      if (blocked != null) throw new InvalidOperationException(blocked);
      if (await context.IsIgnored(path, isFolder, session.MachineId, cancellationToken))
        throw new InvalidOperationException($"This project ignores '{name}', so it would never show up. Use another name, or change the project's Ignore properties.");

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockScans(session.MachineId, cancellationToken);

      // An archived row is an earlier file at this path. Taking it over keeps its id and history, as the scanner does.
      var row = await context.Items
        .Where(i => i.MachineId == session.MachineId && i.FilePath == path
          && (i.ItemTypeId == (int)AItemType.RelativeFileModel || i.ItemTypeId == (int)AItemType.RelativeFolderModel))
        .OrderBy(i => i.IsArchived).ThenBy(i => i.Id)
        .FirstOrDefaultAsync(cancellationToken);
      if (File.Exists(path) || Directory.Exists(path)) {
        var asItem = row is { IsArchived: false } ? $" as item {row.Id}" : "";
        throw new InvalidOperationException($"'{name}' already exists in {parent.Name}{asItem}.");
      }
      if (!Directory.Exists(parent.FilePath)) throw new DirectoryNotFoundException($"{parent.FilePath} is no longer on disk.");

      var isMade = false;
      try {
        if (text == null) {
          Directory.CreateDirectory(path);
          isMade = true;
        } else {
          text = TextFileWriter.ToLf(text).Replace("\n", Environment.NewLine);
          await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true);
          isMade = true;
          await file.WriteAsync(new UTF8Encoding(false).GetBytes(text), cancellationToken);
        }

        if (row == null) {
          var maxRank = await context.Items.Where(i => i.ParentId == parentId).MaxAsync(i => (int?)i.Rank, cancellationToken) ?? 0;
          row = new Item { MachineId = session.MachineId, Rank = maxRank + 1 };
          context.Items.Add(row);
        }
        FileSystemInfo entry = isFolder ? new DirectoryInfo(path) : new FileInfo(path);
        row.ParentId = parentId;
        row.ItemTypeId = (int)(isFolder ? AItemType.RelativeFolderModel : AItemType.RelativeFileModel);
        row.IsFolder = isFolder;
        row.IsArchived = false;
        row.Name = name;
        row.FilePath = path;
        row.Extension = isFolder ? null : ItemFileExt.ExtensionOf(name);
        row.SizeInBytes = entry is FileInfo made ? made.Length : null;
        row.Created = entry.CreationTimeUtc;
        row.Modified = entry.LastWriteTimeUtc;
        row.Indexed = null;
        await context.SaveChangesAsync(cancellationToken);      // gives a new row its id

        context.AddChange(row.Id, session.SessionId, (int)cmd, ChangeLogExt.Added, null, text ?? "");
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
      } catch {
        if (isMade) Remove(path, isFolder);
        throw;
      }

      return new AddedItemDto {
        Id = row.Id,
        ParentId = parentId,
        Name = name,
        FilePath = path,
        ContentHash = text == null ? null : ContentHash.Of(text),
        TotalLines = text == null ? null : PageBudget.SplitLines(text).Count,
        Note = text == "" ? "The file is empty. Fill it with updateItemContent." : null
      };
    }

    internal static async Task<bool> IsIgnored(this FootholdDb context, string path, bool isFolder, int machineId,
        CancellationToken cancellationToken) {

      var projects = await context.Items.AsNoTracking()
        .Where(i => i.MachineId == machineId && !i.IsArchived && i.FilePath != null
          && i.ItemTypeId == (int)AItemType.ProjectFolderModel)
        .Select(i => new { i.Id, Path = i.FilePath! })
        .ToListAsync(cancellationToken);
      var project = projects.Select(p => new { p.Id, Root = ScanFilter.Normalize(p.Path) })
        .Where(p => ScanFilter.IsUnder(path, p.Root))
        .MaxBy(p => p.Root.Length);                             // the innermost one is the one that scans it
      if (project == null) return false;                        // FileGuard has refused these already
      var filter = await context.ReadScanFilter(project.Id, cancellationToken);
      return filter.IsSkipped(project.Root, path, isFolder);
    }

    private static void Remove(string path, bool isFolder) {
      try {
        if (isFolder) Directory.Delete(path); else File.Delete(path);
      } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
        // The scan will add it instead, and the error that brought us here matters more.
      }
    }
  }
}
