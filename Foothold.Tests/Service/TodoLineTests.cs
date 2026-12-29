using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Foothold.Tests.Service {

  /// <summary>Starting and stopping. What a line does with a todo is in RunTodoTests.</summary>
  [TestClass]
  public sealed class TodoLineTests {
    private const int NoGateway = -7;          // its queue is always empty
    private readonly string _folder = Directory.CreateTempSubdirectory("FootholdLine").FullName;

    [TestCleanup]
    public void DeleteFolder() => Directory.Delete(_folder, recursive: true);

    [TestMethod]
    public async Task EmptyLine_WaitsUntilItIsStopped() {
      var line = NewLine();
      line.Start();
      await Task.Delay(200);
      Assert.AreEqual(LineState.Waiting, line.Status.State);
      line.Stop();
      await Until(() => line.Status.State == LineState.Stopped);
      line.Start();
      Assert.AreEqual(LineState.Waiting, line.Status.State);
      await line.StopNow();
      Assert.AreEqual(LineState.Stopped, line.Status.State);
    }

    [TestMethod]
    public async Task SecondFoothold_CannotRunTheSameLine() {
      var (first, second) = (NewLine(), NewLine());
      first.Start();
      await Until(() => File.Exists(Path.Combine(_folder, $"line{NoGateway}.lock")));
      second.Start();
      await Until(() => second.Status.State == LineState.Stopped);
      StringAssert.Contains(second.Status.Last, "Another Foothold");
      await first.StopNow();
    }

    private TodoLine NewLine() => new(NoGateway, "Test line", TestHost.Services.GetRequiredService<IServiceScopeFactory>(), _ => { }, _folder) {
      IdleTime = TimeSpan.FromMilliseconds(50)
    };

    public static async Task Until(Func<bool> isSo) {
      for (var i = 0; i < 200 && !isSo(); i++) await Task.Delay(50);
      Assert.IsTrue(isSo(), "It took more than ten seconds.");
    }
  }
}
