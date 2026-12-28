using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Projects;
using Foothold.Tests.Support;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace Foothold.Tests.Extensions {

  /// <summary>Saves through to real files, then scans to prove that the row already matches the disk.</summary>
  [TestClass]
  public sealed class ItemFileExtTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task RenameAndEditTogether_KeepsTheIdAndLeavesTheScanNothingToDo() {
      var id = await _project.Add("docs/notes.txt", "one");
      var row = await Save(id, "notes.md", "one\r\ntwo");

      Assert.AreEqual(_project.Full("docs/notes.md"), row.FilePath);
      Assert.AreEqual(".md", row.Extension);
      Assert.IsFalse(File.Exists(_project.Full("docs/notes.txt")));

      await ExpectQuietScan();
      Assert.AreEqual(id, await _project.IdOf("docs/notes.md"));
    }

    [TestMethod]
    public async Task FolderRename_KeepsEveryIdBelowIt() {
      var file = await _project.Add("docs/sub/a.txt", "a");
      var folder = await _project.IdOf("docs");
      await Save(folder, "papers", null);
      await _project.Scan();                          // the paths below it are the scanner's job

      Assert.AreEqual(folder, await _project.IdOf("papers"));
      Assert.AreEqual(file, await _project.IdOf("papers/sub/a.txt"));
      await ExpectQuietScan();
    }

    /// <summary>The editor always hands back \r\n, whatever the file uses.</summary>
    [TestMethod]
    public async Task Save_KeepsLineEndingsAndEncoding() {
      await Check("lf.txt", "é\nb\n", new UTF8Encoding(false));
      await Check("crlf.txt", "é\r\nb\r\n", new UTF8Encoding(true));
      await Check("ssms.sql", "é\r\nb", Encoding.Unicode);
      await Check("old.pas", "é\u0085\nb", Encoding.Latin1);

      async Task Check(string name, string text, Encoding encoding) {
        var id = await _project.Add(name, text, encoding);
        var before = File.ReadAllBytes(_project.Full(name));
        await Save(id, name, text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
        CollectionAssert.AreEqual(before, File.ReadAllBytes(_project.Full(name)), name);
      }
    }

    [TestMethod]
    public async Task OldEncoding_SwitchesToUtf8WhenItHasTo() {
      var id = await _project.Add("old.txt", "é", Encoding.Latin1);
      await Save(id, "old.txt", "é €");
      Assert.AreEqual("é €", File.ReadAllText(_project.Full("old.txt")));
    }

    [TestMethod]
    public async Task RenameOntoAnotherFile_ChangesNothing() {
      var id = await _project.Add("a.txt", "a");
      await _project.Add("b.txt", "b");
      await Assert.ThrowsAsync<IOException>(() => Save(id, "b.txt", "new"));

      Assert.AreEqual("a", File.ReadAllText(_project.Full("a.txt")));
      Assert.AreEqual("b", File.ReadAllText(_project.Full("b.txt")));
      await ExpectQuietScan();
    }

    [TestMethod]
    public async Task NameThatIsAPath_IsRefused() {
      var id = await _project.Add("a.txt", "a");
      foreach (var name in new[] { "../a.txt", "x/a.txt", "", "..", "a.txt." }) {
        await Assert.ThrowsAsync<ArgumentException>(() => Save(id, name, null));
      }
      Assert.IsTrue(File.Exists(_project.Full("a.txt")));
    }

    [TestMethod]
    public async Task AnotherMachinesFile_IsRefused() {
      var id = await _project.Add("a.txt", "a");
      var session = TestHost.Session;
      await Assert.ThrowsAsync<InvalidOperationException>(
        () => TestHost.Query(db => db.SaveFileItem(id, session.MachineId + 1, session.SessionId, "a.txt", "new")));
      Assert.AreEqual("a", File.ReadAllText(_project.Full("a.txt")));
    }

    private static Task<Item> Save(int id, string name, string? text) =>
      TestHost.Query(db => db.SaveFileItem(id, TestHost.Session.MachineId, TestHost.Session.SessionId, name, text));

    private async Task ExpectQuietScan() {
      var scan = await TestHost.Send(new ScanProjectFolderCommand(_project.ProjectId));
      Assert.AreEqual((0, 0, 0), (scan.Added, scan.Updated, scan.Archived), "(added, updated, archived)");
    }
  }
}
