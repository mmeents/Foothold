using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Repos {

  /// <summary>
  /// Makes a repo item, its branches and the git columns of the files below its folder match what git says. Reads only
  /// what is on this machine: it doesn't fetch. The files themselves are the scanner's, so that runs first.
  /// </summary>
  public record RefreshRepoCommand(int RepoId) : IMcpRequest, IRequest<RepoStatusDto>;

  /// <param name="Changed">Tracked files that differ from the last commit.</param>
  /// <param name="Tracked">Files and folders in the tree that are in the last commit.</param>
  public record RepoStatusDto(int RepoId, string Name, string Branch, string Commit, int Changed, int Untracked, int Branches, int Tracked);

  public class RefreshRepoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<RefreshRepoCommand, RepoStatusDto> {

    public async Task<RepoStatusDto> Handle(RefreshRepoCommand request, CancellationToken cancellationToken) {
      var (found, folder) = await context.FindRepo(request.RepoId, session.MachineId, cancellationToken);
      if (!GitFolder.IsRoot(folder)) throw new InvalidOperationException($"There is no repo in {folder} yet. Clone it first.");
      if (await ProjectOf(found.ParentId, cancellationToken) is int projectId)
        await mediator.Send(new ScanProjectFolderCommand(projectId), cancellationToken);
      var state = GitFolder.Read(folder);

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockScans(session.MachineId, cancellationToken);
      var repo = await context.Items.Include(i => i.Properties).FirstOrDefaultAsync(i => i.Id == request.RepoId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"{found.Name} was removed meanwhile.");

      var branchId = await SyncBranches(repo, state, cancellationToken);
      void Set(string name, string value, bool isLogged = false) {
        if (isLogged) context.AddChange(repo.Id, session.SessionId, ChangeLogExt.FromApp, name, repo.Prop(name), value);
        repo.SetProp(name, value);
      }
      if (repo.Prop(Cx.ItRepoUrl).Length == 0) Set(Cx.ItRepoUrl, state.Url, isLogged: true);
      Set(Cx.ItRemoteName, state.RemoteName);
      Set(Cx.ItCurrentBranch, branchId?.ToString() ?? "", isLogged: true);
      Set(Cx.ItLastCommitSha, state.Sha, isLogged: true);
      Set(Cx.ItLastStatusChk, DateTime.UtcNow.ToString("o"));
      Set(Cx.ItIsDirty, (state.Changed > 0).ToString());
      Set(Cx.ItModifiedCount, state.Changed.ToString());
      Set(Cx.ItUntrackedFiles, state.Untracked.ToString());

      var tracked = await MarkFiles(repo.Id, folder, state, cancellationToken);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await mediator.Publish(new ItemsChangedNotification([repo.ParentId!.Value, repo.Id]), cancellationToken);
      return new RepoStatusDto(repo.Id, repo.Name, state.Branch, state.Sha, state.Changed, state.Untracked, state.Branches.Count, tracked);
    }

    // Matched by git's name for it. A branch that is gone is archived, and gets its id back when it returns.
    private async Task<int?> SyncBranches(Item repo, GitState state, CancellationToken cancellationToken) {
      var rows = await context.Items.Include(i => i.Properties)
        .Where(i => i.ParentId == repo.Id && i.ItemTypeId == (int)AItemType.GithubRepoBranchModel)
        .OrderBy(i => i.IsArchived).ThenBy(i => i.Id).ToListAsync(cancellationToken);
      var byName = new Dictionary<string, Item>(StringComparer.Ordinal);
      foreach (var row in rows) byName.TryAdd(row.Prop(Cx.ItFriendlyName), row);

      int? current = null;
      var seen = new HashSet<Item>();
      foreach (var branch in state.Branches) {
        if (!byName.TryGetValue(branch.Name, out var row))
          row = await context.AddItemRow(repo.Id, repo.MachineId, AItemType.GithubRepoBranchModel, branch.Name, cancellationToken);
        seen.Add(row);
        row.IsArchived = false;
        row.SetProp(Cx.ItFriendlyName, branch.Name);
        row.SetProp(Cx.ItBranchName, branch.ShortName);
        row.SetProp(Cx.ItIsRemote, branch.IsRemote.ToString());
        row.SetProp(Cx.ItTrackedBranchName, branch.Tracks ?? "");
        row.SetProp(Cx.ItLastCommitSha, branch.Sha);
        row.SetProp(Cx.ItLastCommitMessage, branch.Message);
        row.SetProp(Cx.ItLastCommitAuthor, branch.Author);
        row.SetProp(Cx.ItLastCommitDate, branch.When?.ToString("o") ?? "");
        if (!branch.IsRemote && branch.Name == state.Branch) current = row.Id;
      }
      foreach (var row in rows.Where(r => !seen.Contains(r))) row.IsArchived = true;
      return current;
    }

    // Only what is in the last commit gets them. Anything else that had them loses them, wherever it is now.
    private async Task<int> MarkFiles(int repoId, string folder, GitState state, CancellationToken cancellationToken) {
      var entries = new Dictionary<string, GitEntry>(StringComparer.OrdinalIgnoreCase);
      foreach (var entry in state.Entries) entries.TryAdd(Path.Combine(folder, entry.Path.Replace('/', Path.DirectorySeparatorChar)), entry);

      var prefix = ScanFilter.AsPrefix(folder);
      var rows = await context.Items.Where(i => i.RepositoryId == repoId
          || (i.MachineId == session.MachineId && !i.IsArchived && i.FilePath != null && i.FilePath.StartsWith(prefix)
            && (i.ItemTypeId == (int)AItemType.RelativeFileModel || i.ItemTypeId == (int)AItemType.RelativeFolderModel)))
        .ToListAsync(cancellationToken);
      var count = 0;
      foreach (var row in rows) {
        var entry = row.IsArchived || row.FilePath == null ? null : entries.GetValueOrDefault(row.FilePath);
        row.RepositoryId = entry == null ? null : repoId;
        row.GitPath = entry?.Path;
        row.GitBlobSha = entry?.Sha;
        if (entry != null) count++;
      }
      return count;
    }

    // The project folder that the repo is in, which is the one that scans its files.
    private async Task<int?> ProjectOf(int? itemId, CancellationToken cancellationToken) {
      while (itemId is int id) {
        var item = await context.Items.AsNoTracking().Where(i => i.Id == id).Select(i => new { i.ItemTypeId, i.ParentId }).FirstOrDefaultAsync(cancellationToken);
        if (item?.ItemTypeId == (int)AItemType.ProjectFolderModel) return id;
        itemId = item?.ParentId;
      }
      return null;
    }
  }
}
