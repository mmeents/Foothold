using Foothold.Core.Constants;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {

  /// <summary>What the scanner and the tools that add files share.</summary>
  public static class ScanExt {

    /// <summary>
    /// Lets one process at a time add file and folder rows on a machine. Otherwise the app's scan and an agent's
    /// addFile could both find that a new file has no row yet, and both add one. Read the rows after this.
    /// </summary>
    /// <remarks>Needs an open transaction, and is let go when that ends.</remarks>
    internal static async Task LockScans(this FootholdDb context, int machineId, CancellationToken cancellationToken) {
      if (context.Database.CurrentTransaction == null) throw new InvalidOperationException("LockScans needs a transaction.");
      var name = $"FootholdScan{machineId}";
      await context.Database.ExecuteSqlAsync($"""
        DECLARE @result int;
        EXEC @result = sp_getapplock @Resource = {name}, @LockMode = 'Exclusive', @LockTimeout = 20000;
        IF @result < 0 RAISERROR('Another scan is still busy. Try again.', 16, 1);
        """, cancellationToken);
    }

    /// <summary>What a project folder ignores, from its properties.</summary>
    internal static async Task<ScanFilter> ReadScanFilter(this FootholdDb context, int projectFolderId, CancellationToken cancellationToken) {
      var ignore = await context.ItemProperties.AsNoTracking()
        .Where(p => p.ItemId == projectFolderId
          && (p.Name == Cx.ItIgnoreFolders || p.Name == Cx.ItIgnoreFiles || p.Name == Cx.ItIgnoreExts))
        .ToDictionaryAsync(p => p.Name, p => p.Value, cancellationToken);
      return ScanFilter.Create(ignore.GetValueOrDefault(Cx.ItIgnoreFolders),
        ignore.GetValueOrDefault(Cx.ItIgnoreFiles), ignore.GetValueOrDefault(Cx.ItIgnoreExts));
    }
  }
}
