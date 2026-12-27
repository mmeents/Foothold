using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests {

  /// <summary>Scans a real temp folder into the real database. Each test gets its own folder and project item.</summary>
  [TestClass]
  public sealed class ScanTests {
    private string _root = "";
    private int _projectId;

    [TestInitialize]
    public async Task CreateProject() {
      _root = Path.Combine(Path.GetTempPath(), "FootholdTests", Guid.NewGuid().ToString("N"));
      _projectId = await AddProject(_root);
    }

    [TestCleanup]
    public void DeleteFolder() {
      if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [TestMethod]
    public async Task FirstScan_MirrorsTheFolder() {
      Write("readme.md");
      Write("src/app/main.cs");
      Write("src/bin/main.dll");     // bin is ignored

      Expect(await Scan(), added: 4);

      Assert.AreEqual(_projectId, (await Live("readme.md"))!.ParentId);
      Assert.AreEqual((await Live("src"))!.Id, (await Live("src/app"))!.ParentId);
      Assert.AreEqual((await Live("src/app"))!.Id, (await Live("src/app/main.cs"))!.ParentId);
      Assert.IsNull(await Live("src/bin"));
    }

    /// <summary>Also proves the file times survive the trip through SQL Server exactly.</summary>
    [TestMethod]
    public async Task ScanWithNoChanges_DoesNothing() {
      Write("a.txt");
      Write("docs/b.txt");
      await Scan();
      Expect(await Scan());
    }

    [TestMethod]
    public async Task Rename_KeepsTheId() {
      Write("docs/notes.txt");
      await Scan();
      var folderId = (await Live("docs"))!.Id;
      var fileId = (await Live("docs/notes.txt"))!.Id;

      File.Move(Full("docs/notes.txt"), Full("docs/notes.md"));
      Expect(await Scan(), updated: 1);
      Assert.AreEqual(fileId, (await Live("docs/notes.md"))!.Id);

      Directory.Move(Full("docs"), Full("papers"));
      Expect(await Scan(), updated: 2);
      Assert.AreEqual(folderId, (await Live("papers"))!.Id);
      Assert.AreEqual(fileId, (await Live("papers/notes.md"))!.Id);
    }

    [TestMethod]
    public async Task Delete_ArchivesAndReturnRevives() {
      Write("a.txt");
      await Scan();
      var id = (await Live("a.txt"))!.Id;

      File.Delete(Full("a.txt"));
      Expect(await Scan(), archived: 1);
      Assert.IsNull(await Live("a.txt"));

      Write("a.txt");
      Expect(await Scan(), updated: 1);
      Assert.AreEqual(id, (await Live("a.txt"))!.Id);
    }

    [TestMethod]
    public async Task IgnoreProperty_AppliesOnTheNextScan() {
      Write("keep.md");
      Write("skip.txt");
      await Scan();

      var ignore = (await TestHost.Load(_projectId)).Properties.Single(p => p.Name == Cx.ItIgnoreExts);
      await TestHost.Send(new AddUpdateItemPropertyCommand(ignore.Id, _projectId, ignore.Name, "txt"));

      Expect(await Scan(), archived: 1);
      Assert.IsNotNull(await Live("keep.md"));
      Assert.IsNull(await Live("skip.txt"));
    }

    /// <summary>Underscore is a wildcard in SQL LIKE, so "my_app" must not also match "myXapp".</summary>
    [TestMethod]
    public async Task Scan_LeavesSiblingProjectsAlone() {
      Write("my_app/one.txt");
      Write("myXapp/two.txt");
      var first = await AddProject(Full("my_app"));
      var second = await AddProject(Full("myXapp"));
      await Scan(first);
      await Scan(second);

      Expect(await Scan(first));
      Assert.IsNotNull(await Live("myXapp/two.txt"));
    }

    [TestMethod]
    public async Task MissingRoot_ThrowsAndArchivesNothing() {
      Write("a.txt");
      await Scan();
      Directory.Delete(_root, recursive: true);

      await Assert.ThrowsExceptionAsync<DirectoryNotFoundException>(() => Scan());
      Assert.IsNotNull(await Live("a.txt"));
    }

    [TestMethod]
    public void Filter_MatchesWholeNames() {
      var filter = ScanFilter.Create("Temp; !dist", null, null);
      Assert.IsTrue(filter.IsSkipped(_root, Full("x/obj/a.cs")));
      Assert.IsTrue(filter.IsSkipped(_root, Full("temp/a.cs")));
      Assert.IsFalse(filter.IsSkipped(_root, Full("Objects/a.cs")), "'obj' matched part of a longer name.");
      Assert.IsFalse(filter.IsSkipped(_root, Full("dist/a.js")), "'!dist' should turn the built-in off.");
    }

    private static async Task<int> AddProject(string path) {
      Directory.CreateDirectory(path);
      var machineId = TestHost.Session.MachineId;
      var item = await TestHost.Send(new CreateItemCommand(
        machineId, (int)AItemType.ProjectFolderModel, Path.GetFileName(path), path, null, machineId));
      return item!.Id;
    }

    private Task<ScanResult> Scan(int? projectId = null) =>
      TestHost.Send(new ScanProjectFolderCommand(projectId ?? _projectId));

    private static void Expect(ScanResult actual, int added = 0, int updated = 0, int archived = 0) =>
      Assert.AreEqual((added, updated, archived), (actual.Added, actual.Updated, actual.Archived), "(added, updated, archived)");

    private string Full(string relative) => Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));

    private void Write(string relative) {
      Directory.CreateDirectory(Path.GetDirectoryName(Full(relative))!);
      File.WriteAllText(Full(relative), relative);
    }

    /// <summary>The unarchived item at this path, or null.</summary>
    private Task<Item?> Live(string relative) {
      var path = Full(relative);
      return TestHost.Query(db => db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.FilePath == path && !i.IsArchived));
    }
  }
}
