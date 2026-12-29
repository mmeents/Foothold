using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Foothold.Core.Handlers.Projects {

  /// <summary>Syncs the items under a ProjectFolderModel with the disk.</summary>
  public record ScanProjectFolderCommand(int ProjectFolderId) : IMcpRequest, IRequest<ScanResult>;

  // Counts only: the pipeline writes the response to MediatorLogs.
  public record ScanResult(int Added, int Updated, int Archived, int Unreadable, long DurationMs);

  public class ScanProjectFolderCommandHandler(
    IDbContextFactory<FootholdDb> dbFactory,
    IAppSessionService session,
    IItemCacheService cache,
    IPublisher publisher,
    ILogger<ScanProjectFolderCommandHandler> logger
  ) : IRequestHandler<ScanProjectFolderCommand, ScanResult> {

    public async Task<ScanResult> Handle(ScanProjectFolderCommand request, CancellationToken cancellationToken) {
      var sw = Stopwatch.StartNew();
      await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

      var folder = await db.Items.FirstOrDefaultAsync(i => i.Id == request.ProjectFolderId && !i.IsArchived
        && i.ItemTypeId == (int)AItemType.ProjectFolderModel, cancellationToken)
        ?? throw new InvalidOperationException($"Project folder {request.ProjectFolderId} not found");

      // The same path can exist on two machines, so scanning another machine's folder would corrupt its rows.
      if (folder.MachineId == null || folder.MachineId != session.MachineId)
        throw new InvalidOperationException($"Project folder {folder.Id} belongs to machine {folder.MachineId}, not {session.MachineId}");
      if (string.IsNullOrWhiteSpace(folder.FilePath))
        throw new InvalidOperationException($"Project folder {folder.Id} has no FilePath");

      var root = ScanFilter.Normalize(folder.FilePath);
      if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"Project root not found: {root}");  // archives nothing

      // Held until the commit, so a file that addFile is making right now isn't added here as well.
      await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
      await db.LockScans(session.MachineId, cancellationToken);
      if (!await db.Items.AnyAsync(i => i.Id == folder.Id && !i.IsArchived, cancellationToken))
        throw new InvalidOperationException($"Project folder {folder.Id} was just removed.");   // while this waited
      var filter = await db.ReadScanFilter(folder.Id, cancellationToken);

      var otherRoots = await db.Items.AsNoTracking()
        .Where(i => i.MachineId == folder.MachineId && i.Id != folder.Id && !i.IsArchived
          && i.ItemTypeId == (int)AItemType.ProjectFolderModel && i.FilePath != null)
        .Select(i => i.FilePath!).ToListAsync(cancellationToken);
      var nested = otherRoots.Select(ScanFilter.Normalize).Where(p => ScanFilter.IsUnder(p, root))
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

      var prefix = ScanFilter.AsPrefix(root);
      var rows = await db.Items
        .Where(i => i.MachineId == folder.MachineId && i.FilePath != null && i.FilePath.StartsWith(prefix)
          && (i.ItemTypeId == (int)AItemType.RelativeFolderModel || i.ItemTypeId == (int)AItemType.RelativeFileModel))
        .ToListAsync(cancellationToken);

      var r = ProjectFolderReconciler.Run(folder, root, filter, rows, nested, cancellationToken);
      db.Items.AddRange(r.Added);
      await db.SaveChangesAsync(cancellationToken);     // one save: the whole scan lands or none of it does
      await transaction.CommitAsync(cancellationToken);

      var changed = r.Added.Concat(r.Updated).Concat(r.Archived).ToList();
      var parentIds = changed.Where(i => i.ParentId != null).Select(i => i.ParentId!.Value).Concat(r.OldParentIds).ToHashSet();
      foreach (var id in changed.Select(i => i.Id).Concat(parentIds)) cache.RemoveCacheItem(id);
      if (parentIds.Count > 0) await publisher.Publish(new ItemsChangedNotification(parentIds), cancellationToken);

      foreach (var dir in r.Unreadable) logger.LogWarning("Scan could not read {Dir}", dir);
      var result = new ScanResult(r.Added.Count, r.Updated.Count, r.Archived.Count, r.Unreadable.Count, sw.ElapsedMilliseconds);
      logger.LogInformation("Scanned {Root}: {Result}", root, result);
      return result;
    }
  }
}
