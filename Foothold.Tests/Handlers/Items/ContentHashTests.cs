using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>The hash getItem hands out, which edits send back to prove the text hasn't changed since.</summary>
  [TestClass]
  public sealed class ContentHashTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task IsTheSameOnEveryPageUntilTheTextChanges() {
      var lines = Enumerable.Range(1, 3000).Select(n => $"line {n} of a file that needs a few pages").ToArray();
      var id = await _project.Add("long.txt", string.Join("\r\n", lines));
      var hash = await HashOf(id);
      Assert.IsNotNull(hash);
      Assert.AreEqual(hash, await HashOf(id, startLine: 2500));

      _project.Write("long.txt", string.Join("\n", lines));          // only the line endings differ
      Assert.AreEqual(hash, await HashOf(id));

      lines[2999] += "!";                                            // far past the first page
      _project.Write("long.txt", string.Join("\n", lines));
      Assert.AreNotEqual(hash, await HashOf(id));
    }

    [TestMethod]
    public async Task IsOnlyGivenForContentThatCanBeRead() {
      Assert.IsNull(await HashOf(await _project.Add(".env", "TOKEN=hunter2")));
      Assert.IsNotNull(await HashOf(await _project.Add("empty.txt", "")));

      var machineId = TestHost.Session.MachineId;
      var todo = (await TestHost.Send(new CreateItemCommand(
        machineId, (int)AItemType.TodoModel, "Hash todo", null, "step one", machineId)))!.Id;
      Assert.IsNotNull(await HashOf(todo));
      Assert.IsNull(await HashOf(todo, property: Cx.ItStatus));
    }

    private static async Task<string?> HashOf(int id, int startLine = 1, string? property = null) =>
      (await TestHost.Send(new GetItemQuery(id, startLine, 1, property)))!.ContentHash;
  }
}
