using LibGit2Sharp;

namespace Foothold.Core.Service {

  /// <param name="Name">As git shows it: main, or origin/main.</param>
  /// <param name="ShortName">Without the remote's name.</param>
  public sealed record GitBranch(string Name, string ShortName, bool IsRemote, string? Tracks, string Sha, string Message, string Author, DateTime? When);

  /// <summary>A file or folder in the last commit. Path has forward slashes and starts at the repo's root.</summary>
  public sealed record GitEntry(string Path, string Sha);

  /// <param name="Branch">The one that is checked out. Empty when it is a commit rather than a branch.</param>
  /// <param name="Sha">The last commit. Empty in a new repo.</param>
  /// <param name="Changed">Tracked files that differ from the last commit, staged or not.</param>
  public sealed record GitState(string RemoteName, string Url, string Branch, string Sha, int Changed, int Untracked,
    IReadOnlyList<GitBranch> Branches, IReadOnlyList<GitEntry> Entries);

  /// <summary>What Foothold does with git, on a folder that holds a repo. It never commits, pushes or deletes.</summary>
  public static class GitFolder {

    /// <summary>True for the folder a repo is in, not for the folders below it.</summary>
    public static bool IsRoot(string? folder) =>
      !string.IsNullOrWhiteSpace(folder) && Path.Combine(folder, ".git") is var git && (Directory.Exists(git) || File.Exists(git));

    /// <summary>The nearest repo that a folder is inside of, or null.</summary>
    public static string? RootAbove(string folder) {
      for (var at = new DirectoryInfo(folder).Parent; at != null; at = at.Parent)
        if (IsRoot(at.FullName)) return at.FullName;
      return null;
    }

    /// <summary>
    /// Throws unless it is an https address or a folder on this machine or network. A name or password in the address
    /// is refused, because it would be stored and logged as plain text.
    /// </summary>
    public static string CheckUrl(string? url) {
      url = url?.Trim() ?? "";
      if (Path.IsPathFullyQualified(url) && Directory.Exists(url)) return url;
      if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
        throw new ArgumentException("The address of a repo has to start with https://, or be a folder that exists.");
      if (address.UserInfo.Length > 0)
        throw new ArgumentException("Leave the name and password out of the address. Use a GitHub credential item for them.");
      return url;
    }

    public static GitState Read(string folder) => Do($"read {folder}", () => {
      using var repo = new Repository(folder);
      var remote = repo.Network.Remotes["origin"] ?? repo.Network.Remotes.FirstOrDefault();
      var status = repo.RetrieveStatus(new StatusOptions { IncludeIgnored = false, RecurseUntrackedDirs = true });
      var untracked = status.Count(e => e.State == FileStatus.NewInWorkdir);
      var branches = repo.Branches.Where(b => !b.FriendlyName.EndsWith("/HEAD", StringComparison.Ordinal)).Select(ToBranch).ToList();
      var entries = new List<GitEntry>();
      if (repo.Head.Tip is { } tip) AddEntries(tip.Tree, entries);
      return new GitState(remote?.Name ?? "", WithoutUser(remote?.Url), repo.Info.IsHeadDetached ? "" : repo.Head.FriendlyName,
        repo.Head.Tip?.Sha ?? "", status.Count() - untracked, untracked, branches, entries);
    });

    /// <param name="token">Only for https. Null for a public repo or a folder.</param>
    public static void Clone(string url, string folder, string? user, string? token) => Do($"clone {url}", () => {
      var options = new CloneOptions();
      if (!string.IsNullOrEmpty(token)) {
        var host = new Uri(CheckUrl(url)).Host;
        options.FetchOptions.CredentialsProvider = (asked, _, _) =>
          Uri.TryCreate(asked, UriKind.Absolute, out var to) && to.Scheme == Uri.UriSchemeHttps && to.Host.Equals(host, StringComparison.OrdinalIgnoreCase)
            ? new UsernamePasswordCredentials { Username = string.IsNullOrWhiteSpace(user) ? "git" : user, Password = token }
            : throw new InvalidOperationException($"{url} led to another address, so the credential was not sent.");
      }
      return Repository.Clone(url, folder, options);
    });

    /// <summary>
    /// Switches to a branch. For one that is only on the remote it makes a local one that tracks it, as git does.
    /// Refuses when tracked files have changes.
    /// </summary>
    public static void Checkout(string folder, string branchName) => Do($"check out {branchName}", () => {
      using var repo = new Repository(folder);
      var branch = repo.Branches[branchName] ?? throw new InvalidOperationException($"There is no branch {branchName} any more. Refresh the repo.");
      if (repo.RetrieveStatus(new StatusOptions { IncludeUntracked = false, IncludeIgnored = false }).IsDirty)
        throw new InvalidOperationException("There are changes that are not committed. Commit or undo them first.");
      if (branch.IsRemote) {
        var name = ShortName(branch);
        var local = repo.Branches[name];
        if (local == null) {
          local = repo.CreateBranch(name, branch.Tip);
          repo.Branches.Update(local, b => b.TrackedBranch = branch.CanonicalName);
        }
        branch = local;
      }
      return Commands.Checkout(repo, branch);
    });

    private static GitBranch ToBranch(Branch b) => new(b.FriendlyName, ShortName(b), b.IsRemote, b.TrackedBranch?.FriendlyName,
      b.Tip?.Sha ?? "", b.Tip?.MessageShort ?? "", b.Tip?.Author.Name ?? "", b.Tip?.Author.When.UtcDateTime);

    private static string ShortName(Branch b) =>
      b.IsRemote && b.RemoteName is { Length: > 0 } remote && b.FriendlyName.StartsWith(remote + "/", StringComparison.Ordinal)
        ? b.FriendlyName[(remote.Length + 1)..] : b.FriendlyName;

    // Submodules are left out: their files belong to another repo.
    private static void AddEntries(Tree tree, List<GitEntry> entries) {
      foreach (var entry in tree) {
        if (entry.TargetType == TreeEntryTargetType.GitLink) continue;
        entries.Add(new GitEntry(entry.Path.Replace('\\', '/'), entry.Target.Sha));
        if (entry.Target is Tree below) AddEntries(below, entries);
      }
    }

    private static string WithoutUser(string? url) =>
      Uri.TryCreate(url, UriKind.Absolute, out var address) && address.UserInfo.Length > 0
        ? new UriBuilder(address) { UserName = "", Password = "" }.Uri.ToString() : url ?? "";

    private static T Do<T>(string what, Func<T> work) {
      try {
        return work();
      } catch (LibGit2SharpException ex) {
        throw new InvalidOperationException($"Git could not {what}: {ex.Message}", ex);
      }
    }
  }
}
