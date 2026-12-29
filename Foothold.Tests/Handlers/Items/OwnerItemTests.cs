using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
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

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;

    private static async Task<int> Add(int parentId, AItemType type) =>
      (await TestHost.Send(new AddChildItemCommand(parentId, type, "Test " + type))).Id;
  }
}
