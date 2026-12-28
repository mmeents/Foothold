using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Models;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.Items {

  [TestClass]
  public sealed class ReplaceContentTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task Replace_ChangesOnlyThatTextAndSaysWhereItIs() {
      // Mixed line endings on purpose: the lines nobody touched have to keep theirs.
      var id = await _project.Add("a.cs", "one\r\ntwo\nthree\r\nfour\nfive\r\nsix\r\n");
      var result = await Replace(id, "three", "3a\n3b");

      Assert.AreEqual("one\r\ntwo\n3a\r\n3b\r\nfour\nfive\r\nsix\r\n", Text("a.cs"));
      Assert.AreEqual((3, 4, 7), (result.StartLine, result.EndLine, result.TotalLines));
      Assert.AreEqual("one\ntwo\n3a\n3b\nfour\nfive", result.Content);
      Assert.AreEqual(1, result.ContentStartLine);
      Assert.AreEqual((await TestHost.Send(new GetItemQuery(id)))!.ContentHash, result.ContentHash);
    }

    /// <summary>The app shows an agent's edit because its scan finds one, so the edit must not update the row itself.</summary>
    [TestMethod]
    public async Task Replace_LeavesTheChangeForTheScanToFind() {
      var id = await _project.Add("a.txt", "one");
      await Replace(id, "one", "one and more");
      var scan = await TestHost.Send(new ScanProjectFolderCommand(_project.ProjectId));
      Assert.AreEqual((0, 1, 0), (scan.Added, scan.Updated, scan.Archived), "(added, updated, archived)");
      Assert.AreEqual(id, await _project.IdOf("a.txt"));
    }

    [TestMethod]
    public async Task TextFoundTwiceOrNotAtAll_IsRefused() {
      var id = await _project.Add("a.txt", "x = 1\ny = 2\nx = 1\n");
      StringAssert.Contains(await Refused(id, "x = 1", "x = 3"), "lines 1, 3");
      StringAssert.Contains(await Refused(id, "z = 1", "z = 3"), "not found");
      Assert.AreEqual("x = 1\ny = 2\nx = 1\n", Text("a.txt"));

      await Replace(id, "y = 2\nx = 1", "y = 2\nx = 3");
      Assert.AreEqual("x = 1\ny = 2\nx = 3\n", Text("a.txt"));
    }

    [TestMethod]
    public async Task StaleHash_IsRefused() {
      var id = await _project.Add("a.txt", "one\ntwo");
      var hash = (await TestHost.Send(new GetItemQuery(id)))!.ContentHash;
      _project.Write("a.txt", "one\ntwo\nthree");
      StringAssert.Contains(await Refused(id, "one", "1", hash), "changed since");
      Assert.AreEqual("one\ntwo\nthree", Text("a.txt"));

      hash = (await TestHost.Send(new GetItemQuery(id)))!.ContentHash;
      hash = (await Replace(id, "one", "1", hash)).ContentHash;
      await Replace(id, "two", "2", hash);                 // an edit's own hash is good for the next one
      Assert.AreEqual("1\n2\nthree", Text("a.txt"));
    }

    /// <summary>MCPSharp turns a forgotten parameter into an empty string.</summary>
    [TestMethod]
    public async Task EmptyText_IsRefusedRatherThanDeleting() {
      var id = await _project.Add("a.txt", "one\ntwo");
      await Assert.ThrowsAsync<ArgumentException>(() => Replace(id, "one", ""));
      await Assert.ThrowsAsync<ArgumentException>(() => Replace(id, "", "one"));
      Assert.AreEqual("one\ntwo", Text("a.txt"));
    }

    [TestMethod]
    public async Task CurlyQuotes_StillMatchStraightOnes() {
      var id = await _project.Add("a.cs", "var s = \"it's\";");
      var result = await Replace(id, "\u201Cit\u2019s\u201D", "\"its\"");
      Assert.AreEqual("var s = \"its\";", Text("a.cs"));
      Assert.IsNotNull(result.Note);
    }

    [TestMethod]
    public async Task WhatCannotBeRead_CannotBeEdited() {
      var secret = await _project.Add(".env", "TOKEN=hunter2");
      StringAssert.Contains(await Refused(secret, "hunter2", "x"), "protected");
      Assert.AreEqual("TOKEN=hunter2", Text(".env"));
    }

    /// <summary>Whoever comes second gets an error. Nobody is told an edit worked that another one then undid.</summary>
    [TestMethod]
    public async Task EditsAtTheSameTime_NeverUndoEachOther() {
      if (!OperatingSystem.IsWindows()) return;            // file locks are only advisory elsewhere
      var id = await _project.Add("a.txt", string.Join("\n", Enumerable.Range(0, 20).Select(n => $"line {n:00}")));
      var done = await Task.WhenAll(Enumerable.Range(0, 20).Select(n => Task.Run(async () => {
        try { await Replace(id, $"line {n:00}", $"done {n:00}"); return n; } catch (IOException) { return -1; }
      })));
      var text = Text("a.txt");
      foreach (var n in done.Where(n => n >= 0)) StringAssert.Contains(text, $"done {n:00}");
      Assert.IsTrue(done.Any(n => n >= 0));
    }

    private string Text(string name) => File.ReadAllText(_project.Full(name));

    private static Task<EditResultDto> Replace(int id, string oldText, string newText, string? hash = null) =>
      TestHost.Send(new ReplaceContentCommand(id, oldText, newText, hash));

    private static async Task<string> Refused(int id, string oldText, string newText, string? hash = null) =>
      (await Assert.ThrowsAsync<InvalidOperationException>(() => Replace(id, oldText, newText, hash))).Message;
  }
}
