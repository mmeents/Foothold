using Foothold.Core;
using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace FootholdApp.Services {
  public sealed class ProjectFolderWatcherService(
    IServiceScopeFactory scopes, IDbContextFactory<FootholdDb> dbFactory,
    IAppSessionService session, ILogger<ProjectFolderWatcherService> logger) : BackgroundService {

    // What a watcher was started with. If any of it changes, the watcher is replaced and the folder rescanned.
    private sealed record WatchConfig(string Path, string? Folders, string? Files, string? Exts);

    private readonly ConcurrentDictionary<int, byte> _dirty = new();
    private readonly Dictionary<int, (FileSystemWatcher Watcher, WatchConfig Config)> _watchers = new();
    private FileStream? _lock;

    protected override async Task ExecuteAsync(CancellationToken ct) {
      using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
      var nextCheck = DateTime.MinValue;
      try {
        while (await timer.WaitForNextTickAsync(ct)) {
          if (session.MachineId == 0 || !HaveLock()) continue;  // no session yet, or another instance owns it
          try {
            if (DateTime.UtcNow >= nextCheck) {
              nextCheck = DateTime.UtcNow.AddSeconds(15);
              await SyncWatchersAsync(ct);
            }
          } catch (Exception ex) when (ex is not OperationCanceledException) {
            logger.LogError(ex, "Project folder check failed");
          }
          foreach (var id in _dirty.Keys) {
            _dirty.TryRemove(id, out _);       // clear first: a change mid-scan marks it again
            try {
              using var scope = scopes.CreateScope();
              await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new ScanProjectFolderCommand(id), ct);
            } catch (Exception ex) when (ex is not OperationCanceledException) {
              logger.LogError(ex, "Scan failed for folder {Id}", id);
              Drop(id);                        // next check recreates it and rescans
            }
          }
        }
      } catch (OperationCanceledException) {
      } finally {
        foreach (var id in _watchers.Keys.ToList()) Drop(id);
        _lock?.Dispose();
      }
    }

    private async Task SyncWatchersAsync(CancellationToken ct) {
      await using var db = await dbFactory.CreateDbContextAsync(ct);
      var folders = await db.Items.AsNoTracking()
        .Where(i => i.MachineId == session.MachineId && !i.IsArchived && i.FilePath != null
                 && i.ItemTypeId == (int)AItemType.ProjectFolderModel)
        .Select(i => new {
          i.Id,
          Path = i.FilePath!,
          Folders = i.Properties.Where(p => p.Name == Cx.ItIgnoreFolders).Select(p => p.Value).FirstOrDefault(),
          Files = i.Properties.Where(p => p.Name == Cx.ItIgnoreFiles).Select(p => p.Value).FirstOrDefault(),
          Exts = i.Properties.Where(p => p.Name == Cx.ItIgnoreExts).Select(p => p.Value).FirstOrDefault()
        }).ToListAsync(ct);
      var wanted = folders.ToDictionary(f => f.Id, f => new WatchConfig(f.Path, f.Folders, f.Files, f.Exts));

      foreach (var (id, current) in _watchers.ToList())
        if (!wanted.TryGetValue(id, out var config) || config != current.Config) Drop(id);
      foreach (var (id, config) in wanted)
        if (!_watchers.ContainsKey(id) && Directory.Exists(config.Path)) Watch(id, config);
    }

    private void Watch(int id, WatchConfig config) {
      var root = ScanFilter.Normalize(config.Path);
      var filter = ScanFilter.Create(config.Folders, config.Files, config.Exts);
      void Mark(string path) {
        if (!filter.IsSkipped(root, path)) _dirty[id] = 0;
      }
      var w = new FileSystemWatcher(root) {
        IncludeSubdirectories = true,
        InternalBufferSize = 64 * 1024,
        NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
      };
      w.Created += (_, e) => Mark(e.FullPath);
      w.Changed += (_, e) => Mark(e.FullPath);
      w.Deleted += (_, e) => Mark(e.FullPath);
      w.Renamed += (_, e) => { Mark(e.OldFullPath); Mark(e.FullPath); };
      w.Error += (_, _) => _dirty[id] = 0;     // events were lost, so rescan
      _watchers[id] = (w, config);
      w.EnableRaisingEvents = true;
      _dirty[id] = 0;                          // initial scan
    }

    private void Drop(int id) {
      if (_watchers.Remove(id, out var entry)) entry.Watcher.Dispose();
      _dirty.TryRemove(id, out _);
    }

    private bool HaveLock() {
      if (_lock != null) return true;
      try {
        _lock = new FileStream(Path.Combine(AppPathExt.LogsAppPath, "watcher.lock"),
          FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        return true;
      } catch (IOException) { return false; }
    }
  }
}
