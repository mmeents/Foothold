using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>Names and properties, through the tools.</summary>
  [TestClass]
  public sealed class UpdateItemTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task RenamedFolder_TakesItsFilesAlongAtOnce() {
      var file = await _project.Add("docs/sub/a.txt", "one");
      var folder = await _project.IdOf("docs");
      var result = await Rename(folder, "papers");
      Assert.AreEqual(_project.Full("papers"), result.FilePath);

      await TestHost.Send(new ReplaceContentCommand(file, "one", "two"));      // before any scan
      Assert.AreEqual("two", File.ReadAllText(_project.Full("papers/sub/a.txt")));
      var scan = await TestHost.Send(new ScanProjectFolderCommand(_project.ProjectId));
      Assert.AreEqual((0, 1, 0), (scan.Added, scan.Updated, scan.Archived), "only the edited file");
      Assert.AreEqual(folder, await _project.IdOf("papers"));

      var log = await TestHost.Query(db => db.ChangeLogs.AsNoTracking().SingleAsync(c => c.ItemId == folder));
      Assert.AreEqual(((int)ACmd.CmdUpdateItemName, "docs", "papers"),
        (log.CommandId, ChangeText.Unpack(log.Before), ChangeText.Unpack(log.After)));
    }

    [TestMethod]
    public async Task FileNamesThatWouldGoWrong_AreRefused() {
      var id = await _project.Add("a.txt", "a");
      await _project.Add("b.txt", "b");
      var secret = await _project.Add(".env", "TOKEN=1");
      await Assert.ThrowsAsync<IOException>(() => Rename(id, "b.txt"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Rename(id, "a.log"));        // ignored: it would vanish
      await Assert.ThrowsAsync<InvalidOperationException>(() => Rename(id, ".env.local"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Rename(secret, "open.txt")); // or that would open it up
      foreach (var name in new[] { "", "../a.txt", "x/a.txt" }) await Assert.ThrowsAsync<ArgumentException>(() => Rename(id, name));
      Assert.AreEqual("a", File.ReadAllText(_project.Full("a.txt")));
      Assert.AreEqual("b", File.ReadAllText(_project.Full("b.txt")));
    }

    [TestMethod]
    public async Task RenamedWorkGroup_MovesThePathsBelowIt() {
      var root = TestHost.FreshInstall.Single(i => i.Type == AItemType.WorkGroupModel);
      var group = await Child(root.Id, AItemType.WorkGroupModel, "Old Group");
      var desk = await Child(group.Id, AItemType.DeskModel, "Writer: 1");
      var todo = await Child(desk.Id, AItemType.TodoModel, "Write it");
      StringAssert.EndsWith(desk.FilePath, Path.Combine("Old Group", "Writer_ 1"));
      Assert.IsNull(todo.FilePath);

      await Rename(group.Id, "New Group");
      StringAssert.EndsWith((await TestHost.Load(group.Id)).FilePath, "New Group");
      StringAssert.EndsWith((await TestHost.Load(desk.Id)).FilePath, Path.Combine("New Group", "Writer_ 1"));
      Assert.AreEqual("Write it", (await TestHost.Load(todo.Id)).Name);
    }

    /// <summary>A machine is found by name at startup, and a project folder's path is where its files are.</summary>
    [TestMethod]
    public async Task NamesThatMeanSomething_AreLeftAlone() {
      await Assert.ThrowsAsync<InvalidOperationException>(() => Rename(TestHost.Session.MachineId, "Other"));
      var result = await Rename(_project.ProjectId, "My Project");
      Assert.AreEqual(("My Project", _project.Root), (result.Name, result.FilePath));
    }

    [TestMethod]
    public async Task Property_IsStoredTheWayTheAppDoes() {
      var desk = await Child((await Group()).Id, AItemType.DeskModel, "Desk");
      var todo = await Child(desk.Id, AItemType.TodoModel, "Todo");
      Assert.AreEqual("True", await Set(desk.Id, "enabled", "1"));
      Assert.AreEqual("5", await Set(desk.Id, Cx.ItMaxAttempts, " 5 "));
      var started = ((int)AItemType.TodoInProgress).ToString();
      Assert.AreEqual(started, await Set(todo.Id, Cx.ItStatus, started));
      Assert.AreEqual("a" + Environment.NewLine + "b", await Set(todo.Id, Cx.ItCloseReason, "a\nb"));

      Assert.AreEqual(desk.Id.ToString(), await Set(todo.Id, Cx.ItReferenceItem, desk.Id.ToString()));
      var reference = (await TestHost.Load(todo.Id)).Properties.Single(p => p.Name == Cx.ItReferenceItem);
      Assert.AreEqual((int)AItemType.DeskModel, reference.ReferenceItemTypeId);

      var cleared = await TestHost.Send(new UpdateItemPropertyCommand(todo.Id, Cx.ItCloseReason, ""));
      Assert.IsNotNull(cleared.Note);
      Assert.AreEqual("", await Get(todo.Id, Cx.ItCloseReason));
    }

    [TestMethod]
    public async Task WrongValues_AreRefusedWithTheChoices() {
      var desk = await Child((await Group()).Id, AItemType.DeskModel, "Desk");
      var todo = await Child(desk.Id, AItemType.TodoModel, "Todo");
      await Refused<ArgumentException>(desk.Id, Cx.ItEnabled, "maybe", "true or false");
      await Refused<ArgumentException>(desk.Id, Cx.ItMaxAttempts, "many", "whole number");
      await Refused<ArgumentException>(todo.Id, Cx.ItStatus, "5", ((int)AItemType.TodoInProgress).ToString());
      await Refused<InvalidOperationException>(todo.Id, Cx.ItReferenceItem, "-5", "not found");
      await Refused<InvalidOperationException>(todo.Id, "Statuz", "1", Cx.ItStatus);
      Assert.AreEqual(((int)AItemType.TodoNotStarted).ToString(), await Get(todo.Id, Cx.ItStatus));
    }

    [TestMethod]
    public async Task Password_IsRefused() {
      var store = TestHost.FreshInstall.Single(i => i.Type == AItemType.CredentialStoreModel);
      var creds = await Child(store.Id, AItemType.GitHubCredentialModel, "Creds");
      await Refused<InvalidOperationException>(creds.Id, Cx.ItGithubPAT, "x", "secret");
      Assert.AreEqual("", await Get(creds.Id, Cx.ItGithubPAT));
    }

    private static Task<ItemDto> Group() =>
      Child(TestHost.FreshInstall.Single(i => i.Type == AItemType.WorkGroupModel).Id, AItemType.WorkGroupModel, "Group");

    private static Task<ItemDto> Child(int parentId, AItemType type, string name) =>
      TestHost.Send(new AddChildItemCommand(parentId, type, name));

    private static Task<RenamedItemDto> Rename(int id, string name) => TestHost.Send(new UpdateItemNameCommand(id, name));

    // What comes back has to be what was stored.
    private static async Task<string?> Set(int id, string name, string value) {
      var result = await TestHost.Send(new UpdateItemPropertyCommand(id, name, value));
      Assert.AreEqual(result.Value, await Get(id, result.Name));
      return result.Value;
    }

    private static async Task<string?> Get(int id, string name) =>
      (await TestHost.Load(id)).Properties.Single(p => p.Name == name).Value;

    private static async Task Refused<T>(int id, string name, string value, string because) where T : Exception =>
      StringAssert.Contains((await Assert.ThrowsAsync<T>(() => TestHost.Send(new UpdateItemPropertyCommand(id, name, value)))).Message, because);
  }
}
