using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Handlers.Todos;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>
  /// What the tree's menu does. Deleting a file isn't tested, because every run would leave one in the recycle bin.
  /// </summary>
  [TestClass]
  public sealed class OwnerItemTests {

    /// <summary>A command in ACmd can be given to an agent, and these are the owner's.</summary>
    [TestMethod]
    public void NoTool_AddsProjectsOrRemovesAnything() {
      var names = Enum.GetValues<ACmd>().Select(c => c.McpCode().ToLowerInvariant()).ToList();
      Assert.IsFalse(names.Any(n => n.Contains("archive") || n.Contains("remove") || n == "deleteitem" || n.Contains("project") && n.StartsWith("add")));
    }

    [TestMethod]
    public async Task Archive_TakesEverythingBelowAlong() {
      var root = Installed(AItemType.WorkGroupModel);
      var group = await Add(root, AItemType.WorkGroupModel);
      var desk = await Add(group, AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);
      Assert.AreEqual(3, await TestHost.Send(new RemoveItemCommand(group)));
      foreach (var id in new[] { group, desk, todo }) Assert.IsNull(await TestHost.Send(new GetItemQuery(id)));
      Assert.IsNotNull(await TestHost.Send(new GetItemQuery(root)));
      var log = await TestHost.Query(db => db.ChangeLogs.AsNoTracking().OrderBy(c => c.Id).LastAsync(c => c.ItemId == group));
      Assert.AreEqual(ChangeLogExt.Removed, log.Field);
    }

    [TestMethod]
    public async Task WhatStartupBuilt_CannotBeRemoved() {
      foreach (var item in TestHost.FreshInstall.Where(i => i.Type is not (AItemType.ProjectFolderModel or AItemType.TeamMemberModel)))
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new RemoveItemCommand(item.Id)), item.Type.ToString());
    }

    [TestMethod]
    public async Task Add_OnlyGoesWhereItBelongs() {
      await Assert.ThrowsAsync<InvalidOperationException>(() => Add(Installed(AItemType.WorkGroupModel), AItemType.TodoModel));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Add(TestHost.Session.MachineId, AItemType.MachineModel));
    }

    [TestMethod]
    public async Task DuplicatedDesk_HasItsSettingsButNotItsWork() {
      var desk = await Add(Installed(AItemType.WorkGroupModel), AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);
      await InApp.Save(desk, Cx.ItMaxAttempts, "7");
      await InApp.Save(desk, Cx.ItOnSuccessSendTo, desk.ToString());
      await InApp.Save(desk, Cx.ItCurrentTodo, todo.ToString());

      var copy = await TestHost.Load(await TestHost.Send(new DuplicateItemCommand(desk, "Second desk")));
      Assert.AreEqual(("Second desk", Installed(AItemType.WorkGroupModel)), (copy.Name, copy.ParentId));
      StringAssert.EndsWith(copy.FilePath, "Second desk");
      Assert.AreEqual(("7", desk.ToString(), ""), (copy.Prop(Cx.ItMaxAttempts), copy.Prop(Cx.ItOnSuccessSendTo), copy.Prop(Cx.ItCurrentTodo)));
      Assert.AreEqual(0, copy.Children.Count);
      Assert.AreEqual(todo, (await TestHost.Load(desk)).PropInt(Cx.ItCurrentTodo), "the original is left alone");
    }

    [TestMethod]
    public async Task DuplicatedTodo_IsANewOneThatWaitsForTheOwner() {
      var todo = await Add(await Add(Installed(AItemType.WorkGroupModel), AItemType.DeskModel), AItemType.TodoModel);
      await InApp.Save(todo, Cx.ItUserPromptTemplate, "Do it.");
      await InApp.Save(todo, Cx.ItReferenceItem, todo.ToString());
      await InApp.Save(todo, Cx.ItStatus, ((int)AItemType.TodoCompleteForward).ToString());
      await InApp.Save(todo, Cx.ItConfirmedReady, "True");
      await InApp.Save(todo, Cx.ItCloseReason, "Done.");

      var copy = await TestHost.Load(await TestHost.Send(new DuplicateItemCommand(todo, "Again")));
      Assert.AreEqual(("Do it.", todo, ""), (copy.Prop(Cx.ItUserPromptTemplate), copy.PropInt(Cx.ItReferenceItem), copy.Prop(Cx.ItCloseReason)));
      Assert.AreEqual((int)AItemType.TodoNotStarted, copy.PropInt(Cx.ItStatus));
      Assert.IsFalse(copy.Prop(Cx.ItConfirmedReady).AsBoolean());
    }

    [TestMethod]
    public async Task OnlyWhatCanBeAdded_CanBeDuplicated() {
      var credential = await Add(Installed(AItemType.CredentialStoreModel), AItemType.GitHubCredentialModel);
      foreach (var id in new[] { credential, Installed(AItemType.GatewaysModel), Installed(AItemType.WorkGroupModel), Installed(AItemType.DeskLogModel) })
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new DuplicateItemCommand(id, "Copy")));
    }

    [TestMethod]
    public async Task RemovedProject_KeepsItsFilesAndComesBackWithTheSameIds() {
      using var project = await TempProject.Create();
      var file = await project.Add("docs/a.txt", "a");
      Assert.AreEqual(3, await TestHost.Send(new RemoveItemCommand(project.ProjectId)));
      Assert.AreEqual("a", File.ReadAllText(project.Full("docs/a.txt")));
      Assert.IsNull(await TestHost.Send(new GetItemQuery(file)));

      var again = await TestHost.Send(new AddProjectFolderCommand(project.Root));
      await TestHost.Send(new ScanProjectFolderCommand(again.Id));
      Assert.AreEqual(file, await project.IdOf("docs/a.txt"));
    }

    [TestMethod]
    public async Task RemoveCompleted_LeavesEveryOtherTodo() {
      var (desk, todos) = await DeskWithEveryStatus();
      Assert.AreEqual(new ClearedDeskDto(1, 1), await TestHost.Send(new ClearDeskCommand(desk, OnlyCompleted: true)));
      await ExpectOnDesk(desk, todos.Where(t => t.Key != AItemType.TodoCompleteForward).Select(t => t.Value));
    }

    [TestMethod]
    public async Task EmptyDesk_LeavesOnlyWhatIsBeingWorkedOn() {
      var (desk, todos) = await DeskWithEveryStatus();
      var attempt = await TestHost.Send(new CreateItemCommand(todos[AItemType.TodoFailedForward], (int)AItemType.TodoAttemptModel,
        "Take 1", null, null, TestHost.Session.MachineId));
      Assert.AreEqual(new ClearedDeskDto(4, 1), await TestHost.Send(new ClearDeskCommand(desk, OnlyCompleted: false)));
      await ExpectOnDesk(desk, [todos[AItemType.TodoInProgress]]);
      Assert.IsNull(await TestHost.Send(new GetItemQuery(attempt!.Id)), "a todo's attempts go with it");
      var ids = todos.Values.ToList();
      Assert.AreEqual(4, await TestHost.Query(db => db.ChangeLogs.CountAsync(c => c.Field == ChangeLogExt.Removed && ids.Contains(c.ItemId))));
      Assert.AreEqual(new ClearedDeskDto(0, 1), await TestHost.Send(new ClearDeskCommand(desk, OnlyCompleted: false)));
    }

    [TestMethod]
    public async Task EmptyDesk_KeepsTheCurrentTodoOnlyWhileItIsOpen() {
      var desk = await Add(Installed(AItemType.WorkGroupModel), AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);
      await InApp.Save(desk, Cx.ItCurrentTodo, todo.ToString());
      Assert.AreEqual(new ClearedDeskDto(0, 1), await TestHost.Send(new ClearDeskCommand(desk, OnlyCompleted: false)));
      await InApp.Save(todo, Cx.ItStatus, ((int)AItemType.TodoAbortedPushBack).ToString());
      Assert.AreEqual(new ClearedDeskDto(1, 0), await TestHost.Send(new ClearDeskCommand(desk, OnlyCompleted: false)));
    }

    [TestMethod]
    public async Task OnlyADesk_CanBeCleared() =>
      await Assert.ThrowsAsync<InvalidOperationException>(() =>
        TestHost.Send(new ClearDeskCommand(Installed(AItemType.WorkGroupModel), OnlyCompleted: false)));

    private static async Task<(int Desk, Dictionary<AItemType, int> Todos)> DeskWithEveryStatus() {
      var desk = await Add(Installed(AItemType.WorkGroupModel), AItemType.DeskModel);
      var todos = new Dictionary<AItemType, int>();
      foreach (var status in new[] { AItemType.TodoNotStarted, AItemType.TodoInProgress, AItemType.TodoCompleteForward,
          AItemType.TodoAbortedPushBack, AItemType.TodoFailedForward }) {
        todos[status] = await Add(desk, AItemType.TodoModel);
        await InApp.Save(todos[status], Cx.ItStatus, ((int)status).ToString());
      }
      return (desk, todos);
    }

    private static async Task ExpectOnDesk(int desk, IEnumerable<int> todos) =>
      CollectionAssert.AreEquivalent(todos.ToList(),
        await TestHost.Query(db => db.Items.Where(i => i.ParentId == desk && !i.IsArchived).Select(i => i.Id).ToListAsync()));

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;

    private static async Task<int> Add(int parentId, AItemType type) =>
      (await TestHost.Send(new AddChildItemCommand(parentId, type, "Test " + type))).Id;
  }
}
