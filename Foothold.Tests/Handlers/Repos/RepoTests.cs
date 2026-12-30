using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Repos;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using LibGit2Sharp;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Repos {

  /// <summary>With real repos in temp folders. They are cloned from a folder, so nothing here needs the network.</summary>
  [TestClass]
  public sealed class RepoTests {
    private readonly string _origin = Path.Combine(Path.GetTempPath(), "FootholdTests", Guid.NewGuid().ToString("N"));
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteBoth() {
      MakeWritable(_project.Root);
      _project.Dispose();
      if (!Directory.Exists(_origin)) return;
      MakeWritable(_origin);
      Directory.Delete(_origin, recursive: true);
    }

    [TestMethod]
    public async Task FolderWithARepo_IsReadAtOnce() {
      var sha = Commit(_project.Root, "docs/a.txt", "a");
      _project.Write("new.txt", "new");
      var repo = await TestHost.Load(await TestHost.Send(new AddRepoCommand(_project.ProjectId)));
      Assert.AreEqual((sha, "False", "0", "1"),
        (repo.Prop(Cx.ItLastCommitSha), repo.Prop(Cx.ItIsDirty), repo.Prop(Cx.ItModifiedCount), repo.Prop(Cx.ItUntrackedFiles)));
      Assert.AreEqual(BranchOf(_project.Root), (await TestHost.Load(repo.PropInt(Cx.ItCurrentBranch))).Name);

      var file = await TestHost.Load(await _project.IdOf("docs/a.txt"));
      Assert.AreEqual(((int?)repo.Id, "docs/a.txt", 40), (file.RepositoryId, file.GitPath, file.GitBlobSha?.Length));
      Assert.AreEqual((int?)repo.Id, (await TestHost.Load(await _project.IdOf("docs"))).RepositoryId);
      Assert.IsNull((await TestHost.Load(await _project.IdOf("new.txt"))).RepositoryId);

      _project.Write("docs/a.txt", "changed");
      var status = await TestHost.Send(new RefreshRepoCommand(repo.Id));
      Assert.AreEqual((1, 1), (status.Changed, status.Untracked));
    }

    [TestMethod]
    public async Task Clone_BringsTheFilesIntoTheTreeOnce() {
      Commit(_origin, "src/a.txt", "a");
      var repo = await TestHost.Send(new AddRepoCommand(_project.ProjectId, _origin));
      await Refused(new RefreshRepoCommand(repo));                 // nothing to read yet
      var status = await TestHost.Send(new CloneRepoCommand(repo));
      Assert.AreEqual((BranchOf(_origin), 0, 0, 2), (status.Branch, status.Changed, status.Untracked, status.Tracked));
      Assert.AreEqual("a", File.ReadAllText(_project.Full("src/a.txt")));
      Assert.AreEqual((int?)repo, (await TestHost.Load(await _project.IdOf("src/a.txt"))).RepositoryId);
      await Refused(new CloneRepoCommand(repo));                   // not empty any more
    }

    [TestMethod]
    public async Task Checkout_SwitchesUnlessThereAreChanges() {
      Commit(_origin, "a.txt", "a");
      var main = BranchOf(_origin);
      using (var origin = new Repository(_origin)) Commands.Checkout(origin, origin.CreateBranch("feature"));
      Commit(_origin, "b.txt", "b");
      using (var origin = new Repository(_origin)) Commands.Checkout(origin, main);

      var repo = await TestHost.Send(new AddRepoCommand(_project.ProjectId, _origin));
      await TestHost.Send(new CloneRepoCommand(repo));
      Assert.IsFalse(File.Exists(_project.Full("b.txt")));
      var mainId = await Branch(repo, main);

      var status = await TestHost.Send(new CheckoutBranchCommand(await Branch(repo, "origin/feature")));
      Assert.AreEqual("feature", status.Branch);
      Assert.AreEqual((int?)repo, (await TestHost.Load(await _project.IdOf("b.txt"))).RepositoryId);
      Assert.AreEqual("origin/feature", (await TestHost.Load(await Branch(repo, "feature"))).Prop(Cx.ItTrackedBranchName));

      _project.Write("a.txt", "not committed");
      await Refused(new CheckoutBranchCommand(mainId));
      Assert.AreEqual("not committed", File.ReadAllText(_project.Full("a.txt")));
    }

    [TestMethod]
    public async Task DeletedBranch_IsArchivedAndComesBackWithItsId() {
      Commit(_project.Root, "a.txt", "a");
      using (var git = new Repository(_project.Root)) git.CreateBranch("side");
      var repo = await TestHost.Send(new AddRepoCommand(_project.ProjectId));
      var side = await Branch(repo, "side");
      using (var git = new Repository(_project.Root)) git.Branches.Remove("side");
      await TestHost.Send(new RefreshRepoCommand(repo));
      Assert.IsNull(await TestHost.Send(new GetItemQuery(side)));
      using (var git = new Repository(_project.Root)) git.CreateBranch("side");
      await TestHost.Send(new RefreshRepoCommand(repo));
      Assert.AreEqual(side, await Branch(repo, "side"));
    }

    [TestMethod]
    public async Task RemovedRepo_StaysOnDiskAndLetsGoOfItsFiles() {
      Commit(_project.Root, "a.txt", "a");
      var repo = await TestHost.Send(new AddRepoCommand(_project.ProjectId));
      await TestHost.Send(new RemoveItemCommand(repo));
      Assert.IsTrue(GitFolder.IsRoot(_project.Root));
      var file = await TestHost.Load(await _project.IdOf("a.txt"));
      Assert.AreEqual(((int?)null, (string?)null, (string?)null), (file.RepositoryId, file.GitPath, file.GitBlobSha));
    }

    [TestMethod]
    public async Task OneRepoInAFolder_AndNoneBelowIt() {
      Commit(_project.Root, "docs/a.txt", "a");
      await TestHost.Send(new AddRepoCommand(_project.ProjectId));
      await Refused(new AddRepoCommand(_project.ProjectId));
      await Refused(new AddRepoCommand(await _project.IdOf("docs"), "https://github.com/a/b"));
    }

    [TestMethod]
    public void Address_IsHttpsWithoutAPasswordOrAFolder() {
      Assert.AreEqual("https://github.com/a/b.git", GitFolder.CheckUrl(" https://github.com/a/b.git "));
      Assert.AreEqual(_project.Root, GitFolder.CheckUrl(_project.Root));
      foreach (var url in new[] { "", "http://github.com/a/b", "https://me:secret@github.com/a/b", "git@github.com:a/b.git", _origin })
        Assert.Throws<ArgumentException>(() => GitFolder.CheckUrl(url), url);
    }

    /// <summary>The owner's token goes to that address.</summary>
    [TestMethod]
    public async Task Agent_CannotChangeTheAddress() {
      Commit(_project.Root, "a.txt", "a");
      var repo = await TestHost.Send(new AddRepoCommand(_project.ProjectId));
      await Refused(new UpdateItemPropertyCommand(repo, Cx.ItRepoUrl, "https://example.com/a/b"));
    }

    private static Task Refused<T>(MediatR.IRequest<T> request) => Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(request));

    private static async Task<int> Branch(int repoId, string name) => await TestHost.Query(db => db.Items
      .Where(i => i.ParentId == repoId && i.Name == name && !i.IsArchived).Select(i => i.Id).SingleAsync());

    private static string BranchOf(string folder) {
      using var repo = new Repository(folder);
      return repo.Head.FriendlyName;
    }

    private static string Commit(string folder, string file, string text) {
      if (!GitFolder.IsRoot(folder)) Repository.Init(folder);
      var path = Path.Combine(folder, file.Replace('/', Path.DirectorySeparatorChar));
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);
      File.WriteAllText(path, text);
      using var repo = new Repository(folder);
      Commands.Stage(repo, file);
      var me = new Signature("Test", "test@example.com", DateTimeOffset.UtcNow);
      return repo.Commit("Adds " + file, me, me).Sha;
    }

    // Git makes its object files read only, and those can't be deleted.
    private static void MakeWritable(string folder) {
      foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
    }
  }
}
