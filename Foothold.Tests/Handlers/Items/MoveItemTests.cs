using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>What dragging an item in the tree does.</summary>
  [TestClass]
  public sealed class MoveItemTests {

    [TestMethod]
    public async Task File_MovesOnDiskAndKeepsItsId() {
      using var project = await TempProject.Create();
      var file = await project.Add("docs/a.txt", "a");
      await project.Add("other/b.txt", "b");
      var other = await project.IdOf("other");

      await Move(file, other);
      Assert.IsFalse(File.Exists(project.Full("docs/a.txt")));
      Assert.AreEqual("a", File.ReadAllText(project.Full("other/a.txt")));
      var moved = await TestHost.Load(file);
      Assert.AreEqual(((int?)other, project.Full("other/a.txt")), ((int?)moved.ParentId, moved.FilePath));
      await ScanFindsNothing(project);

      var fields = await TestHost.Query(db => db.ChangeLogs.AsNoTracking().Where(c => c.ItemId == file).Select(c => c.Field).ToListAsync());
      CollectionAssert.IsSubsetOf(new[] { ChangeLogExt.Parent, ChangeLogExt.FilePath }, fields);
    }

    [TestMethod]
    public async Task Folder_TakesWhatIsBelowAlong() {
      using var project = await TempProject.Create();
      var file = await project.Add("docs/deep/a.txt", "a");
      await project.Add("other/b.txt", "b");
      var docs = await project.IdOf("docs");

      await Move(docs, await project.IdOf("other"));
      Assert.AreEqual(project.Full("other/docs/deep/a.txt"), (await TestHost.Load(file)).FilePath);
      Assert.AreEqual("a", File.ReadAllText(project.Full("other/docs/deep/a.txt")));
      await ScanFindsNothing(project);
    }

    [TestMethod]
    public async Task File_MovesToAnotherProject() {
      using var from = await TempProject.Create();
      using var to = await TempProject.Create();
      var file = await from.Add("a.txt", "a");
      await Move(file, to.ProjectId);
      await ScanFindsNothing(from);
      await ScanFindsNothing(to);
      Assert.AreEqual(file, await to.IdOf("a.txt"));
    }

    [TestMethod]
    public async Task TakenName_IsRefusedAndNothingMoves() {
      using var project = await TempProject.Create();
      var file = await project.Add("docs/a.txt", "mine");
      await project.Add("other/a.txt", "theirs");
      await Refused(file, await project.IdOf("other"));
      Assert.AreEqual("mine", File.ReadAllText(project.Full("docs/a.txt")));
      Assert.AreEqual("theirs", File.ReadAllText(project.Full("other/a.txt")));
      Assert.AreEqual(project.Full("docs/a.txt"), (await TestHost.Load(file)).FilePath);
    }

    [TestMethod]
    public async Task Folder_DoesNotGoInsideItself() {
      using var project = await TempProject.Create();
      await project.Add("docs/deep/a.txt", "a");
      var docs = await project.IdOf("docs");
      await Refused(docs, docs);
      await Refused(docs, await project.IdOf("docs/deep"));
      Assert.IsTrue(File.Exists(project.Full("docs/deep/a.txt")));
    }

    [TestMethod]
    public async Task ProjectFolder_MovesInTheTreeOnly() {
      using var project = await TempProject.Create();
      var file = await project.Add("a.txt", "a");
      await Move(project.ProjectId, TestHost.Session.OrganizationId);
      var moved = await TestHost.Load(project.ProjectId);
      Assert.AreEqual(((int?)TestHost.Session.OrganizationId, project.Root), ((int?)moved.ParentId, moved.FilePath));
      await ScanFindsNothing(project);
      Assert.AreEqual(file, await project.IdOf("a.txt"));
    }

    [TestMethod]
    public async Task Desk_TakesItsPathAndTodosAlong() {
      var root = Installed(AItemType.WorkGroupModel);
      var group = await Add(root, AItemType.WorkGroupModel);
      var desk = await Add(root, AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);
      await Move(desk, group);
      var moved = await TestHost.Load(desk);
      Assert.AreEqual((int?)group, (int?)moved.ParentId);
      Assert.AreEqual(Path.Combine((await TestHost.Load(group)).FilePath!, Path.GetFileName(moved.FilePath!)), moved.FilePath);
      Assert.AreEqual((int?)desk, (int?)(await TestHost.Load(todo)).ParentId);
    }

    [TestMethod]
    public async Task Todo_StaysWhileItsDeskWorksOnIt() {
      var root = Installed(AItemType.WorkGroupModel);
      var desk = await Add(root, AItemType.DeskModel);
      var next = await Add(root, AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);

      await InApp.Save(todo, Cx.ItStatus, ((int)AItemType.TodoInProgress).ToString());
      await Refused(todo, next);
      await InApp.Save(todo, Cx.ItStatus, ((int)AItemType.TodoNotStarted).ToString());
      await InApp.Save(desk, Cx.ItCurrentTodo, todo.ToString());
      await Refused(todo, next);
      await InApp.Save(desk, Cx.ItCurrentTodo, "");
      await Move(todo, next);
      Assert.AreEqual((int?)next, (int?)(await TestHost.Load(todo)).ParentId);
    }

    [TestMethod]
    public async Task WhatDoesNotFit_IsRefused() {
      using var project = await TempProject.Create();
      var file = await project.Add("a.txt", "a");
      var root = Installed(AItemType.WorkGroupModel);
      var group = await Add(root, AItemType.WorkGroupModel);
      await Refused(file, project.ProjectId);                                  // it is there already
      await Refused(file, root);
      await Refused(root, group);                                              // startup built it
      await Refused(Installed(AItemType.DeskLogModel), group);
      await Refused(Installed(AItemType.GatewaysModel), group);
    }

    private static Task<MovedItemDto> Move(int itemId, int targetId) => TestHost.Send(new MoveItemCommand(itemId, targetId));

    private static Task Refused(int itemId, int targetId) =>
      Assert.ThrowsAsync<InvalidOperationException>(() => Move(itemId, targetId));

    // The rows have to be what the scanner would have written.
    private static async Task ScanFindsNothing(TempProject project) {
      var scan = await TestHost.Send(new ScanProjectFolderCommand(project.ProjectId));
      Assert.AreEqual((0, 0, 0), (scan.Added, scan.Updated, scan.Archived));
    }

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;

    private static async Task<int> Add(int parentId, AItemType type) =>
      (await TestHost.Send(new AddChildItemCommand(parentId, type, $"Move {type} {Guid.NewGuid():N}"))).Id;
  }
}
