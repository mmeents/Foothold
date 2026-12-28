using Foothold.Core.Handlers.Items;
using Foothold.Core.Models;
using Foothold.Tests.Support;
using MediatR;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>Append, delete and overwrite. ReplaceContentTests covers the checks that all edits share.</summary>
  [TestClass]
  public sealed class EditContentTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task Append_StartsOnANewLineAndKeepsTheEnding() {
      await Check("one\r\ntwo\r\n", "one\r\ntwo\r\nthree\r\nfour\r\n", 3);
      await Check("one\ntwo", "one\ntwo\nthree\nfour", 3);
      await Check("", "three" + Environment.NewLine + "four", 1);

      async Task Check(string before, string after, int startLine) {
        var id = await _project.Add("a.txt", before);
        var result = await TestHost.Send(new AppendItemContentCommand(id, "three\nfour"));
        Assert.AreEqual(after, Text("a.txt"));
        Assert.AreEqual((startLine, startLine + 1, startLine + 1), (result.StartLine, result.EndLine, result.TotalLines));
      }
    }

    [TestMethod]
    public async Task Delete_TakesExactlyThoseLines() {
      await Check("1\r\n\r\n3\r\n\r\n5\r\n", 3, 3, "1\r\n\r\n\r\n5\r\n");      // both blank lines stay
      await Check("1\n2\n3\n4\n", 2, 3, "1\n4\n");
      await Check("1\n2\n3\n", 1, 0, "2\n3\n");                                // no end line: just the one
      await Check("1\n2\n3", 3, 3, "1\n2");
      await Check("1\n2\n3\n", 3, 3, "1\n2\n");
      await Check("1\n2\n", 1, 2, "");

      async Task Check(string before, int first, int last, string after) {
        var id = await _project.Add("a.txt", before);
        var result = await TestHost.Send(new DeleteItemContentLinesCommand(id, first, last, await Hash(id)));
        Assert.AreEqual(after, Text("a.txt"));
        Assert.AreEqual(await Hash(id), result.ContentHash);
      }
    }

    [TestMethod]
    public async Task Delete_OutsideTheTextIsRefused() {
      var id = await _project.Add("a.txt", "1\n2\n3\n");
      var hash = await Hash(id);
      foreach (var (first, last) in new[] { (0, 0), (0, 2), (3, 2), (2, 4), (4, 4) }) {
        await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new DeleteItemContentLinesCommand(id, first, last, hash)));
      }
      Assert.AreEqual("1\n2\n3\n", Text("a.txt"));
    }

    [TestMethod]
    public async Task Overwrite_ReplacesEverythingInTheFilesOwnStyle() {
      var id = await _project.Add("a.txt", "one\r\ntwo\r\n");
      var result = await TestHost.Send(new UpdateItemContentCommand(id, "1\n2\n3", await Hash(id)));
      Assert.AreEqual("1\r\n2\r\n3\r\n", Text("a.txt"));
      Assert.AreEqual((1, 3, 3), (result.StartLine, result.EndLine, result.TotalLines));

      var longText = string.Join("\n", Enumerable.Range(1, 500));
      Assert.IsNull((await TestHost.Send(new UpdateItemContentCommand(id, longText, result.ContentHash))).Content);

      var empty = await _project.Add("empty.txt", "");
      await TestHost.Send(new UpdateItemContentCommand(empty, "first", null));      // nothing there to lose
      Assert.AreEqual("first", Text("empty.txt"));
    }

    [TestMethod]
    public async Task DeleteAndOverwrite_NeedTheHash() {
      var id = await _project.Add("a.txt", "one\ntwo");
      var old = await Hash(id);
      _project.Write("a.txt", "zero\none\ntwo");
      foreach (var hash in new[] { null, "", old }) {
        await Refused(new DeleteItemContentLinesCommand(id, 1, 1, hash));
        await Refused(new UpdateItemContentCommand(id, "new", hash));
      }
      await Refused(new AppendItemContentCommand(id, "three", old));
      Assert.AreEqual("zero\none\ntwo", Text("a.txt"));

      static async Task Refused(IRequest<EditResultDto> request) =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(request));
    }

    [TestMethod]
    public async Task EmptyText_IsRefused() {
      var id = await _project.Add("a.txt", "one");
      var hash = await Hash(id);
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new AppendItemContentCommand(id, "", hash)));
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new UpdateItemContentCommand(id, "", hash)));
      Assert.AreEqual("one", Text("a.txt"));
    }

    private string Text(string name) => File.ReadAllText(_project.Full(name));

    private static async Task<string?> Hash(int id) => (await TestHost.Send(new GetItemQuery(id)))!.ContentHash;
  }
}
