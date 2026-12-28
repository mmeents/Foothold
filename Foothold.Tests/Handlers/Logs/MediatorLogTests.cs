using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Logs;
using Foothold.Core.Handlers.Projects;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.Logs {

  [TestClass]
  public sealed class MediatorLogTests {

    [TestMethod]
    public async Task Calls_ShowUpNewestFirstWithTheirTextApart() {
      const int missing = -123456;                           // recognizable, since other tests' calls are in the log too
      await TestHost.Send(new GetItemQuery(missing));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new ScanProjectFolderCommand(missing)));

      var scan = await WaitFor(nameof(ScanProjectFolderCommand));
      var get = await WaitFor(nameof(GetItemQuery));
      Assert.IsTrue(scan.Id > get.Id);
      Assert.AreEqual((false, true), (scan.Success, get.Success));
      Assert.AreEqual((TestHost.Provider, TestHost.Provider), (scan.Provider, get.Provider));
      Assert.IsTrue(scan.ErrorStart is { Length: > 0 and <= 300 });
      Assert.IsNull(get.ErrorStart);

      var rows = await TestHost.Send(new GetMediatorLogsQuery(get.Id - 1));
      CollectionAssert.AreEqual(rows.OrderByDescending(r => r.Id).ToList(), rows);
      Assert.AreEqual(get.Id, rows[^1].Id);
      var older = await TestHost.Send(new GetMediatorLogsQuery(BeforeId: scan.Id));
      Assert.IsTrue(older.All(r => r.Id < scan.Id) && older.Any(r => r.Id == get.Id));
      var withoutScans = await TestHost.Send(new GetMediatorLogsQuery(get.Id - 1, HideScans: true));
      Assert.IsTrue(withoutScans.Any(r => r.Id == get.Id) && withoutScans.All(r => r.OpName != nameof(ScanProjectFolderCommand)));

      // The log is written in the background, so it can take a moment.
      async Task<MediatorLogRow> WaitFor(string opName) {
        for (var n = 0; n < 50; n++) {
          foreach (var row in (await TestHost.Send(new GetMediatorLogsQuery())).Where(r => r.OpName == opName)) {
            var text = await TestHost.Send(new GetMediatorLogTextQuery(row.Id));
            if (text!.InputJson.Contains(missing.ToString())) return row;
          }
          await Task.Delay(100);
        }
        throw new TimeoutException($"{opName} was not logged.");
      }
    }
  }
}
