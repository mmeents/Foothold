using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Changes;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Items {

  [TestClass]
  public sealed class AddItemTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task FolderAndFile_AreOnDiskAndLeaveTheScanNothingToDo() {
      var folder = await TestHost.Send(new AddFolderCommand(_project.ProjectId, "docs"));
      var file = await AddFile(folder.Id, "notes.md", "one\ntwo\n");

      Assert.AreEqual("one\ntwo\n".Replace("\n", Environment.NewLine), File.ReadAllText(_project.Full("docs/notes.md")));
      Assert.AreEqual((folder.Id, 2), (file.ParentId, file.TotalLines));
      Assert.AreEqual((await TestHost.Send(new GetItemQuery(file.Id)))!.ContentHash, file.ContentHash);
      Assert.AreEqual((_project.ProjectId, _project.Full("docs")), (folder.ParentId, folder.FilePath));
      Assert.IsNull(folder.ContentHash);

      await ExpectQuietScan();
      Assert.AreEqual(file.Id, await _project.IdOf("docs/notes.md"));
      await TestHost.Send(new UpdateItemContentCommand(file.Id, "three", file.ContentHash));      // its hash is good for an edit
    }

    [TestMethod]
    public async Task Adding_IsLoggedWithTheTextAndTheParent() {
      var folder = await TestHost.Send(new AddFolderCommand(_project.ProjectId, "docs"));
      var file = await AddFile(folder.Id, "a.txt", "one");
      var empty = await AddFile(folder.Id, "empty.txt", "");
      Assert.IsNotNull(empty.Note);

      var changes = (await TestHost.Send(new GetUnreviewedChangesQuery()))
        .Where(c => c.ItemId == folder.Id || c.ItemId == file.Id || c.ItemId == empty.Id).ToDictionary(c => c.ItemId);
      foreach (var (added, tool) in new[] { (folder, "addFolder"), (file, "addFile"), (empty, "addFile") }) {
        var change = changes[added.Id];
        Assert.AreEqual((ChangeLogExt.Added, tool, (int?)added.ParentId, true), (change.Field, change.Tool, change.ParentId, change.HasText));
      }
      var text = await TestHost.Send(new GetChangeTextQuery(changes[file.Id].Id));
      Assert.IsNull(text!.Before);
      Assert.AreEqual("one", text.After);
    }

    [TestMethod]
    public async Task ExistingFile_IsNeverOverwritten() {
      var id = await _project.Add("a.txt", "keep");
      _project.Write("new.txt", "not scanned yet");
      StringAssert.Contains(await Refused(_project.ProjectId, "a.txt"), $"item {id}");
      StringAssert.Contains(await Refused(_project.ProjectId, "new.txt"), "already exists");
      Assert.AreEqual("keep", File.ReadAllText(_project.Full("a.txt")));
      Assert.AreEqual("not scanned yet", File.ReadAllText(_project.Full("new.txt")));
    }

    [TestMethod]
    public async Task DeletedFile_ComesBackWithItsId() {
      var id = await _project.Add("a.txt", "one");
      File.Delete(_project.Full("a.txt"));
      await _project.Scan();
      Assert.AreEqual(id, (await AddFile(_project.ProjectId, "a.txt", "two")).Id);
      await ExpectQuietScan();
    }

    [TestMethod]
    public async Task WhatWouldNotWork_IsRefused() {
      StringAssert.Contains(await Refused(_project.ProjectId, ".env"), "protected");
      StringAssert.Contains(await Refused(_project.ProjectId, "a.log"), "ignores");
      StringAssert.Contains(await Refused(TestHost.Session.MachineId, "a.txt"), nameof(AItemType.MachineModel));
      foreach (var name in new[] { null, "", "../a.txt", "x/a.txt", ".." }) {
        await Assert.ThrowsAsync<ArgumentException>(() => AddFile(_project.ProjectId, name, "x"));
      }

      var ignore = (await TestHost.Load(_project.ProjectId)).Properties.Single(p => p.Name == Cx.ItIgnoreFolders);
      await TestHost.Send(new AddUpdateItemPropertyCommand(ignore.Id, _project.ProjectId, ignore.Name, "temp"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddFolderCommand(_project.ProjectId, "temp")));
      Assert.AreEqual(0, Directory.GetFileSystemEntries(_project.Root).Length);
    }

    /// <summary>The app scans while agents add. Every file has to end up with exactly one row.</summary>
    [TestMethod]
    public async Task ScansAtTheSameTime_AddNothingTwice() {
      var work = Enumerable.Range(0, 20).Select(n => Task.Run(async () => {
        await AddFile(_project.ProjectId, $"f{n:00}.txt", "x");
        if (n % 4 == 0) await _project.Scan();
      }));
      await Task.WhenAll(work);
      await ExpectQuietScan();
      var names = await TestHost.Query(db => db.Items.AsNoTracking()
        .Where(i => i.ParentId == _project.ProjectId).Select(i => i.Name).ToListAsync());
      Assert.AreEqual((20, 20), (names.Count, names.Distinct().Count()), "(rows, names)");
    }

    private static Task<AddedItemDto> AddFile(int parentId, string? name, string text) =>
      TestHost.Send(new AddFileCommand(parentId, name, text));

    private static async Task<string> Refused(int parentId, string name) =>
      (await Assert.ThrowsAsync<InvalidOperationException>(() => AddFile(parentId, name, "x"))).Message;

    private async Task ExpectQuietScan() {
      var scan = await TestHost.Send(new ScanProjectFolderCommand(_project.ProjectId));
      Assert.AreEqual((0, 0, 0), (scan.Added, scan.Updated, scan.Archived), "(added, updated, archived)");
    }
  }
}
