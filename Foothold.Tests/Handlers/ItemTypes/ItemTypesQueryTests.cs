using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.ItemTypes;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.ItemTypes {

  [TestClass]
  public sealed class ItemTypesQueryTests {

    [TestMethod]
    public async Task Zero_ListsGroupsAndTreeTypesAndFits() {
      var rows = (await TestHost.Send(new GetItemTypesQuery()))!;
      var ids = rows.Select(r => r.Id).ToList();
      CollectionAssert.Contains(ids, (int)AItemType.TodoStatuses);
      CollectionAssert.Contains(ids, (int)AItemType.RelativeFileModel);
      CollectionAssert.DoesNotContain(ids, (int)AItemType.TodoNotStarted);     // ask for its group to see it
      Assert.IsTrue(rows.Single(r => r.Id == (int)AItemType.MachineModel).ItemCount > 0);
      Assert.IsTrue(rows.McpLength() <= Cx.resultMcpMaxCharLength);
    }

    [TestMethod]
    public async Task Group_ListsItselfThenItsValues() {
      var rows = (await TestHost.Send(new GetItemTypesQuery((int)AItemType.TodoStatuses)))!;
      Assert.AreEqual((int)AItemType.TodoStatuses, rows[0].Id);
      Assert.IsTrue(rows.Skip(1).Any(r => r.Id == (int)AItemType.TodoNotStarted));
      Assert.IsNull(rows[0].ItemCount);
    }

    [TestMethod]
    public async Task Commands_ComeFromTheirOwnTable() {
      var rows = (await TestHost.Send(new GetItemTypesQuery((int)AItemType.McpCommands)))!;
      Assert.IsTrue(rows.Any(r => r.Name == "getItem"));
    }

    [TestMethod]
    public async Task UnknownType_IsNull() => Assert.IsNull(await TestHost.Send(new GetItemTypesQuery(999_999)));

    [TestMethod]
    public async Task Lookup_OffersLogDesksAsDesksAndShortensContent() {
      var machineId = TestHost.Session.MachineId;
      var desk = await TestHost.Send(new CreateItemCommand(
        machineId, (int)AItemType.DeskModel, "Lookup desk", null, new string('x', 5000), machineId));
      var logDesk = TestHost.FreshInstall.Single(i => i.Type == AItemType.DeskLogModel).Id;

      var found = await TestHost.Send(new GetItemsByItemTypeQuery((int)AItemType.DeskModel));
      Assert.IsTrue(found.Any(l => (int)l.Value == logDesk));
      Assert.AreEqual(200, found.Single(l => (int)l.Value == desk!.Id).Description!.Length);

      var logDesks = await TestHost.Send(new GetItemsByItemTypeQuery((int)AItemType.DeskLogModel));
      Assert.IsFalse(logDesks.Any(l => (int)l.Value == desk!.Id), "A desk is not a log desk.");
    }
  }
}
