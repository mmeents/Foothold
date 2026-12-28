using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>The same edit tools on items whose text is in the database.</summary>
  [TestClass]
  public sealed class EditRowTests {

    [TestMethod]
    public async Task EveryEditTool_WorksOnATodo() {
      var id = await Add("one\r\ntwo\r\nthree");
      var result = await TestHost.Send(new ReplaceContentCommand(id, "two", "2"));
      Assert.AreEqual("one\r\n2\r\nthree", await Text(id));             // keeps the line endings the form saved
      result = await TestHost.Send(new AppendItemContentCommand(id, "four", result.ContentHash));
      result = await TestHost.Send(new DeleteItemContentLinesCommand(id, 1, 0, result.ContentHash));
      Assert.AreEqual("2\r\nthree\r\nfour", await Text(id));
      Assert.AreEqual((await TestHost.Send(new GetItemQuery(id)))!.ContentHash, result.ContentHash);
      await TestHost.Send(new UpdateItemContentCommand(id, "new", result.ContentHash));
      Assert.AreEqual("new", await Text(id));

      var logs = await TestHost.Query(db => db.ChangeLogs.AsNoTracking().Where(c => c.ItemId == id).OrderBy(c => c.Id).ToListAsync());
      CollectionAssert.AreEqual(
        new[] { ACmd.CmdReplaceContent, ACmd.CmdAppendItemContent, ACmd.CmdDeleteItemContentLines, ACmd.CmdUpdateItemContent },
        logs.Select(l => (ACmd)l.CommandId).ToArray());
      Assert.AreEqual("one\r\ntwo\r\nthree", ChangeText.Unpack(logs[0].Before));
    }

    [TestMethod]
    public async Task EmptyItem_CanBeFilled() {
      var id = await Add(null);
      await TestHost.Send(new UpdateItemContentCommand(id, "first", ""));
      Assert.AreEqual("first", await Text(id));
    }

    [TestMethod]
    public async Task StaleOrMissingHash_IsRefused() {
      var id = await Add("one");
      var old = (await TestHost.Send(new GetItemQuery(id)))!.ContentHash;
      await TestHost.Send(new AppendItemContentCommand(id, "two"));
      foreach (var hash in new[] { null, "", old }) {
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new UpdateItemContentCommand(id, "new", hash)));
      }
      Assert.AreEqual("one" + Environment.NewLine + "two", await Text(id));
    }

    /// <summary>Unlike a locked file the row makes the others wait, so all of them get in.</summary>
    [TestMethod]
    public async Task EditsAtTheSameTime_AllArrive() {
      var id = await Add("start");
      await Task.WhenAll(Enumerable.Range(0, 20).Select(n =>
        Task.Run(() => TestHost.Send(new AppendItemContentCommand(id, $"line {n:00}")))));
      var lines = (await Text(id))!.Split(Environment.NewLine);
      Assert.AreEqual(21, lines.Length);
      for (var n = 0; n < 20; n++) CollectionAssert.Contains(lines, $"line {n:00}");
    }

    private static async Task<int> Add(string? content) =>
      (await TestHost.Send(new CreateItemCommand(TestHost.Session.MachineId, (int)AItemType.TodoModel, "Todo", null, content)))!.Id;

    private static async Task<string?> Text(int id) => (await TestHost.Load(id)).Content;
  }
}
