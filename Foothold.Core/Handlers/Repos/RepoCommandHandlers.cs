using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Repos {

  // For the app's menu only. Not in ACmd, so no agent can be given them.

  /// <summary>
  /// Adds a repo item to a folder. The repo is that folder: when it holds one already the address comes from there and
  /// the item is filled in at once, and otherwise it is ready to be cloned.
  /// </summary>
  /// <param name="Url">Not needed when the folder holds a repo.</param>
  public record AddRepoCommand(int FolderId, string? Url = null) : IMcpRequest, IRequest<int>;

  /// <summary>Clones a repo into its folder, which has to be empty. With its credential when it has one.</summary>
  public record CloneRepoCommand(int RepoId) : IMcpRequest, IRequest<RepoStatusDto>;

  /// <summary>Switches the files on disk to a branch. Refuses when tracked files have changes.</summary>
  public record CheckoutBranchCommand(int BranchId) : IMcpRequest, IRequest<RepoStatusDto>;

  internal static class RepoExt {
    /// <summary>A repo item with its properties, and the folder that it is about: its parent's, so it follows a move.</summary>
    internal static async Task<(Item Repo, string Folder)> FindRepo(this FootholdDb context, int repoId, int machineId, CancellationToken cancellationToken) {
      var repo = await context.Items.AsNoTracking().Include(i => i.Properties).Include(i => i.Parent)
        .FirstOrDefaultAsync(i => i.Id == repoId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {repoId} was not found.");
      if (repo.ItemTypeId != (int)AItemType.GithubRepoModel) throw new InvalidOperationException($"{repo.Name} is not a repo.");
      if (repo.MachineId != machineId) throw new InvalidOperationException($"{repo.Name} is on another machine.");
      if (string.IsNullOrWhiteSpace(repo.Parent?.FilePath)) throw new InvalidOperationException($"{repo.Name} is not in a folder.");
      return (repo, ScanFilter.Normalize(repo.Parent.FilePath));
    }
  }

  public class AddRepoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<AddRepoCommand, int> {

    public async Task<int> Handle(AddRepoCommand request, CancellationToken cancellationToken) {
      var parent = await context.Items.AsNoTracking()
        .FirstOrDefaultAsync(i => i.Id == request.FolderId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.FolderId} was not found.");
      if ((AItemType)parent.ItemTypeId is not (AItemType.ProjectFolderModel or AItemType.RelativeFolderModel) || string.IsNullOrWhiteSpace(parent.FilePath))
        throw new InvalidOperationException("A repo goes in a project folder or a folder inside one.");
      if (parent.MachineId != session.MachineId) throw new InvalidOperationException($"{parent.Name} is not on this machine.");

      var folder = ScanFilter.Normalize(parent.FilePath);
      var isThere = GitFolder.IsRoot(folder);
      if (!isThere && GitFolder.RootAbove(folder) is { } above) throw new InvalidOperationException($"{folder} is part of the repo in {above}.");
      await CheckNoOther(folder, cancellationToken);
      var url = isThere ? GitFolder.Read(folder).Url : GitFolder.CheckUrl(request.Url);

      var name = Path.GetFileName(url.TrimEnd('/', '\\'));
      if (name.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
      if (name.Length == 0) name = parent.Name;

      var repoId = await Add(parent, name, url, cancellationToken);
      await mediator.Publish(new ItemsChangedNotification([parent.Id]), cancellationToken);
      if (isThere) await mediator.Send(new RefreshRepoCommand(repoId), cancellationToken);
      return repoId;
    }

    // Its transaction has to be over before the refresh, which uses the same connection for its own.
    private async Task<int> Add(Item parent, string name, string url, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var repo = await context.AddItemRow(parent.Id, parent.MachineId, AItemType.GithubRepoModel, name, cancellationToken);
      repo.SetProp(Cx.ItRepoUrl, url);
      context.AddChange(repo.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      return repo.Id;
    }

    // A file can only say that it is in one repo.
    private async Task CheckNoOther(string folder, CancellationToken cancellationToken) {
      var others = await context.Items.AsNoTracking()
        .Where(i => i.ItemTypeId == (int)AItemType.GithubRepoModel && !i.IsArchived && i.MachineId == session.MachineId
          && i.Parent != null && i.Parent.FilePath != null)
        .Select(i => new { i.Id, i.Name, Folder = i.Parent!.FilePath! }).ToListAsync(cancellationToken);
      foreach (var other in others) {
        var path = ScanFilter.Normalize(other.Folder);
        if (path.Equals(folder, StringComparison.OrdinalIgnoreCase) || ScanFilter.IsUnder(path, folder) || ScanFilter.IsUnder(folder, path))
          throw new InvalidOperationException($"Repo {other.Id} {other.Name} is in {path} already.");
      }
    }
  }

  public class CloneRepoCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session, ICryptoService crypto)
    : IRequestHandler<CloneRepoCommand, RepoStatusDto> {

    public async Task<RepoStatusDto> Handle(CloneRepoCommand request, CancellationToken cancellationToken) {
      var (repo, folder) = await context.FindRepo(request.RepoId, session.MachineId, cancellationToken);
      var url = GitFolder.CheckUrl(repo.Prop(Cx.ItRepoUrl));       // it can have been changed since it was added
      if (GitFolder.RootAbove(folder) is { } above) throw new InvalidOperationException($"{folder} is part of the repo in {above}.");
      Directory.CreateDirectory(folder);
      if (Directory.EnumerateFileSystemEntries(folder).Any())
        throw new InvalidOperationException($"{folder} is not empty. A repo can only be cloned into an empty folder.");

      var (user, token) = await Credential(repo, cancellationToken);
      GitFolder.Clone(url, folder, user, token);
      return await mediator.Send(new RefreshRepoCommand(repo.Id), cancellationToken);
    }

    private async Task<(string? User, string? Token)> Credential(Item repo, CancellationToken cancellationToken) {
      var id = repo.PropInt(Cx.ItGithubCreds);
      if (id == 0) return (null, null);
      var credential = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == id && !i.IsArchived && i.ItemTypeId == (int)AItemType.GitHubCredentialModel, cancellationToken)
        ?? throw new InvalidOperationException($"The credential of {repo.Name} is gone. Choose another one in {Cx.ItGithubCreds}, or none for a public repo.");
      var secret = credential.Prop(Cx.ItGithubPAT);
      if (secret.Length == 0) throw new InvalidOperationException($"{credential.Name} has no {Cx.ItGithubPAT}.");
      return (credential.Prop(Cx.ItGithubUser), crypto.Decrypt(secret));
    }
  }

  public class CheckoutBranchCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<CheckoutBranchCommand, RepoStatusDto> {

    public async Task<RepoStatusDto> Handle(CheckoutBranchCommand request, CancellationToken cancellationToken) {
      var branch = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == request.BranchId && !i.IsArchived && i.ItemTypeId == (int)AItemType.GithubRepoBranchModel, cancellationToken)
        ?? throw new InvalidOperationException($"There is no branch with id {request.BranchId}.");
      var (repo, folder) = await context.FindRepo(branch.ParentId ?? 0, session.MachineId, cancellationToken);
      GitFolder.Checkout(folder, branch.Prop(Cx.ItFriendlyName));
      return await mediator.Send(new RefreshRepoCommand(repo.Id), cancellationToken);
    }
  }
}
