using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Tests.Support;

namespace Foothold.Tests.Handlers.Items {

  [TestClass]
  public sealed class FindItemsQueryTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task ListProjects_FindsTheProjectAndWhereItIs() {
      await _project.Add("a.txt", "a");
      // Other tests leave their projects behind, so look for this one rather than counting.
      var found = await TestHost.Send(new SearchItemsQuery(Path.GetFileName(_project.Root), (int)AItemType.ProjectFolderModel));
      var hit = found.Items.Single();
      Assert.AreEqual(_project.ProjectId, hit.Id);
      Assert.AreEqual(_project.Root, hit.FilePath);
      Assert.AreEqual(1, hit.NodeCount);
      Assert.IsNotNull(hit.MachineName);

      var projects = await TestHost.Send(new ListProjectsQuery());
      Assert.IsTrue(projects.Items.Count > 0);
      Assert.IsTrue(projects.Items.All(p => p.TypeId == (int)AItemType.ProjectFolderModel));
    }

    [TestMethod]
    public async Task Search_PutsTheClosestNameFirstAndSkipsArchived() {
      var word = "w" + Guid.NewGuid().ToString("N");
      _project.Write($"{word}-longer.cs", "1");
      _project.Write($"{word}.cs", "2");
      _project.Write($"gone-{word}.cs", "3");
      await _project.Scan();
      File.Delete(_project.Full($"gone-{word}.cs"));
      await _project.Scan();

      var found = await TestHost.Send(new SearchItemsQuery(word));
      CollectionAssert.AreEqual(new[] { $"{word}.cs", $"{word}-longer.cs" }, found.Items.Select(i => i.Name).ToArray());
      Assert.AreEqual(2, found.Total);
    }

    [TestMethod]
    public async Task Search_ForALongNameSlightlyWrong_FindsItByItsWords() {
      var word = "zq" + new string(Guid.NewGuid().ToString("N").Where(char.IsLetter).ToArray());
      var right = await _project.Add($"{word}ScanProjectFolderCommandHandler.cs", "1");
      var close = await _project.Add($"{word}ScanTests.cs", "2");
      var found = await TestHost.Send(new SearchItemsQuery($"{word}ScanProjectHandler"));
      Assert.IsNotNull(found.Note);
      Assert.AreEqual(right, found.Items[0].Id);             // has all four words
      Assert.IsTrue(found.Items.Any(i => i.Id == close));    // has two of them, just enough

      Assert.IsNull((await TestHost.Send(new SearchItemsQuery(word))).Note);
      Assert.AreEqual(0, (await TestHost.Send(new SearchItemsQuery(word + "x"))).Total);     // one word: found or not
    }

    /// <summary>Underscore and percent are wildcards in SQL LIKE.</summary>
    [TestMethod]
    public async Task Search_TakesTheTextLiterally() {
      var word = "w" + Guid.NewGuid().ToString("N");
      _project.Write($"{word}_x.txt", "1");
      _project.Write($"{word}-x.txt", "2");
      await _project.Scan();
      Assert.AreEqual($"{word}_x.txt", (await TestHost.Send(new SearchItemsQuery($"{word}_"))).Items.Single().Name);
    }

    [TestMethod]
    public async Task Search_PagesWithoutLosingAMatch() {
      var word = "w" + Guid.NewGuid().ToString("N");
      for (var n = 0; n < 120; n++) _project.Write($"{word}-{n:000}-{new string('n', 80)}.txt", "x");
      await _project.Scan();

      var names = new List<string>();
      int? next = 1;
      while (next != null) {
        var page = await TestHost.Send(new SearchItemsQuery(word, MaxResults: 1000, Start: next.Value));
        Assert.AreEqual(120, page.Total);
        Assert.IsTrue(page.McpLength() <= Cx.resultMcpMaxCharLength);
        Assert.IsTrue(page.Next == null || page.Next > next, "Paging went nowhere.");
        names.AddRange(page.Items.Select(i => i.Name));
        next = page.Next;
      }
      Assert.AreEqual(120, names.Distinct().Count());
      Assert.AreEqual(120, names.Count);
    }

    /// <summary>MCPSharp ignores a parameter's default and sends 0, which once meant one result.</summary>
    [TestMethod]
    public async Task Search_WithZerosForWhatWasLeftOut_UsesTheDefaults() {
      var word = "w" + Guid.NewGuid().ToString("N");
      for (var n = 0; n < 25; n++) _project.Write($"{word}-{n:00}.txt", "x");
      await _project.Scan();
      Assert.AreEqual(20, (await TestHost.Send(new SearchItemsQuery(word, 0, 0, 0))).Items.Count);
      Assert.AreEqual(25, (await TestHost.Send(new SearchItemsQuery(word, ForApp: true))).Items.Count);
    }

    /// <summary>What the Find tab shows for an id, to tell where the item is.</summary>
    [TestMethod]
    public async Task ItemPath_NamesAllThatItIsUnder() {
      var id = await _project.Add("src/a.txt", "a");
      var folder = await _project.IdOf("src");
      var path = await TestHost.Query(db => db.GetItemPath(id));
      var project = $"{_project.ProjectId} {Path.GetFileName(_project.Root)}";
      StringAssert.EndsWith(path, $" > {project} > {folder} src > {id} a.txt");
      StringAssert.Contains(path, $"{TestHost.Session.MachineId} ");
      Assert.AreEqual("", await TestHost.Query(db => db.GetItemPath(-1)));
    }

    [TestMethod]
    public async Task Search_ByTypeAlone_ListsThem() {
      await _project.Add("src/a.txt", "a");
      var found = await TestHost.Send(new SearchItemsQuery("", (int)AItemType.RelativeFolderModel, 100));
      Assert.IsTrue(found.Total > 0);
      Assert.IsTrue(found.Items.All(i => i.TypeId == (int)AItemType.RelativeFolderModel));
    }

    [TestMethod]
    public async Task Search_ForNothing_IsRefused() =>
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new SearchItemsQuery("  ")));
  }
}
