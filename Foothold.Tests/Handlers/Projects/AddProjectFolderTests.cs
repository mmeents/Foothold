using Foothold.Core.Enums;
using Foothold.Core.Handlers.Projects;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.Projects {

  [TestClass]
  public sealed class AddProjectFolderTests {
    private readonly string _root = Path.Combine(Path.GetTempPath(), "FootholdTests", Guid.NewGuid().ToString("N"));

    [TestInitialize]
    public void CreateFolder() => Directory.CreateDirectory(_root);

    [TestCleanup]
    public void DeleteFolder() => Directory.Delete(_root, recursive: true);

    [TestMethod]
    public async Task Added_ItCanBeScanned() {
      File.WriteAllText(Path.Combine(_root, "a.txt"), "a");
      var item = await TestHost.Send(new AddProjectFolderCommand(_root + Path.DirectorySeparatorChar));
      Assert.AreEqual((Path.GetFileName(_root), (int)AItemType.ProjectFolderModel, TestHost.Session.MachineId),
        (item.Name, item.ItemTypeId, item.MachineId ?? 0));
      Assert.AreEqual(1, (await TestHost.Send(new ScanProjectFolderCommand(item.Id))).Added);
    }

    [TestMethod]
    public async Task WhatCannotBeAProject_IsRefused() {
      await TestHost.Send(new AddProjectFolderCommand(_root));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddProjectFolderCommand(_root.ToUpperInvariant())));
      await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TestHost.Send(new AddProjectFolderCommand(Path.Combine(_root, "missing"))));
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new AddProjectFolderCommand(Path.GetPathRoot(_root)!)));
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new AddProjectFolderCommand("relative")));
    }
  }
}
