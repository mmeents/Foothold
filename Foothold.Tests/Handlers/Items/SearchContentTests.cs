using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Models;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.Items {

  [TestClass]
  public sealed class SearchContentTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task Search_SaysWhichLinesOfWhichFiles() {
      var a = await _project.Add("src/a.cs", "one\r\nint Total = 1;\r\nthree\r\nreturn total;\r\n");
      var b = await _project.Add("src/sub/b.txt", "total");
      await _project.Add("c.cs", "nothing here");

      var found = await Search("total");
      Assert.AreEqual((2, (int?)null), (found.Total, found.Next));
      CollectionAssert.AreEqual(new[] { a, b }, found.Items.Select(i => i.Id).ToArray());
      CollectionAssert.AreEqual(new[] { new ContentLineDto(2, "int Total = 1;"), new ContentLineDto(4, "return total;") }, found.Items[0].Lines);

      Assert.AreEqual(1, (await Search("Total", matchCase: true)).Items.Single().LineCount);
      Assert.AreEqual(a, (await Search("total", name: ".cs")).Items.Single().Id);
      Assert.AreEqual(b, (await Search("total", await _project.IdOf("src/sub"))).Items.Single().Id);
      Assert.AreEqual(b, (await Search("total", b)).Items.Single().Id);
    }

    /// <summary>An agent searches right after an edit, before any scan.</summary>
    [TestMethod]
    public async Task Search_SeesAnEditAtOnce() {
      var id = await _project.Add("a.txt", "before");
      await TestHost.Send(new ReplaceContentCommand(id, "before", "after"));
      Assert.AreEqual(id, (await Search("after")).Items.Single().Id);
      Assert.AreEqual(0, (await Search("before")).Total);
    }

    [TestMethod]
    public async Task Search_NeverLooksInsideSecrets() {
      await _project.Add(".env", "TOKEN=hunter2");
      Assert.AreEqual(0, (await Search("hunter2")).Total);
    }

    [TestMethod]
    public async Task Search_Everywhere_IncludesNotes() {
      var word = "w" + Guid.NewGuid().ToString("N");
      var file = await _project.Add("a.txt", word);
      var todo = (await TestHost.Send(new CreateItemCommand(TestHost.Session.MachineId, (int)AItemType.TodoModel, "Todo", null, "first\r\n" + word)))!;
      var found = await Search(word, 0);
      CollectionAssert.AreEqual(new[] { file, todo.Id }, found.Items.Select(i => i.Id).ToArray());
      Assert.AreEqual(2, found.Items[1].Lines.Single().Line);
      Assert.AreEqual(1, (await Search(word)).Total);        // in the project: only the file
    }

    /// <summary>Items can be below a file or a folder, such as a survey, and a search there finds their text as well.</summary>
    [TestMethod]
    public async Task Search_InAnItem_IncludesTheNotesBelowIt() {
      var file = await _project.Add("a.bin.txt", "nothing");
      var top = await AddNote(file, AItemType.SurveyModel, "Top", "needle 100% [x]_");
      var deep = await AddNote(top, AItemType.QuestionModel, "Deep", "one\r\nNeedle 100% [x]_");
      await AddNote(_project.ProjectId, AItemType.TestResultModel, "Run 1", "needle 100% [x]_");

      foreach (var scope in new[] { _project.ProjectId, file, top }) {
        var found = await Search("needle 100% [x]_", scope);
        CollectionAssert.AreEquivalent(new[] { top, deep }, found.Items.Select(i => i.Id).ToArray(), $"In {scope}.");
        Assert.AreEqual($"{top} Top", found.Items.Single(i => i.Id == deep).Parent);
      }
      Assert.AreEqual(deep, (await Search("needle", deep)).Items.Single().Id);
      Assert.AreEqual(deep, (await Search("needle", name: "eep")).Items.Single().Id);
      Assert.AreEqual(deep, (await Search("Needle", matchCase: true)).Items.Single().Id);
      Assert.AreEqual(0, (await Search("100% x", file)).Total);
    }

    private static async Task<int> AddNote(int parentId, AItemType type, string name, string content) =>
      (await TestHost.Send(new CreateItemCommand(parentId, (int)type, name, null, content)))!.Id;

    [TestMethod]
    public async Task Search_PagesAndStaysWithinOneResponse() {
      var line = new string('x', 300) + "needle" + new string('"', 300);
      for (var n = 0; n < 60; n++) _project.Write($"f{n:00}.txt", string.Join("\n", Enumerable.Repeat(line, 30)));
      await _project.Scan();

      var ids = new List<int>();
      int? next = 1;
      while (next != null) {
        var page = await Search("needle", start: next.Value, max: 100);
        Assert.AreEqual(60, page.Total);
        Assert.IsTrue(page.McpLength() <= Cx.resultMcpMaxCharLength);
        Assert.IsTrue(page.Next == null || page.Next > next, "Paging went nowhere.");
        Assert.IsTrue(page.Items.All(i => i.LineCount == 30 && i.Lines.All(l => l.Text.Contains("needle"))));
        ids.AddRange(page.Items.Select(i => i.Id));
        next = page.Next;
      }
      Assert.AreEqual((60, 60), (ids.Count, ids.Distinct().Count()));
    }

    /// <summary>The Find tab shows a person what the agents find, only more of it at a time.</summary>
    [TestMethod]
    public async Task Search_ForTheApp_FindsTheSameWithLongerPages() {
      for (var n = 0; n < 30; n++) _project.Write($"f{n:00}.txt", string.Join("\n", Enumerable.Repeat("needle", 12)));
      var many = await _project.Add("many.txt", string.Join("\n", Enumerable.Repeat("needle", 120)));
      await _project.Scan();

      var forAgent = await Search("needle");
      var forApp = await TestHost.Send(new SearchContentQuery("needle", _project.ProjectId, ForApp: true));
      Assert.AreEqual((31, 31, (int?)null), (forApp.Total, forApp.Items.Count, forApp.Next));
      Assert.AreEqual((31, 20, (int?)21), (forAgent.Total, forAgent.Items.Count, forAgent.Next));
      CollectionAssert.AreEqual(forAgent.Items.Select(i => i.Id).ToArray(), forApp.Items.Take(20).Select(i => i.Id).ToArray());
      Assert.AreEqual(10, forAgent.Items[0].Lines.Count);
      Assert.AreEqual(12, forApp.Items[0].Lines.Count);

      var inOne = await TestHost.Send(new SearchContentQuery("needle", many, ForApp: true));
      Assert.AreEqual((120, (string?)null), (inOne.Items.Single().Lines.Count, inOne.Note));
    }

    [TestMethod]
    public async Task WhatCannotBeSearched_IsRefused() {
      foreach (var text in new[] { null, "", "  ", "a\nb" })
        await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new SearchContentQuery(text)));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Search("a", TestHost.Session.MachineId));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Search("a", -1));
    }

    private Task<ContentHitsDto> Search(string text, int? inItem = null, string name = "", bool matchCase = false, int max = 0, int start = 0) =>
      TestHost.Send(new SearchContentQuery(text, inItem ?? _project.ProjectId, name, matchCase, max, start));
  }
}
