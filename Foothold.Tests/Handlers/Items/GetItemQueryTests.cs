using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Models;
using Foothold.Tests.Support;
using System.Text;
using System.Text.Json;

namespace Foothold.Tests.Handlers.Items {

  /// <summary>Reads real files in a temp project, and stored items, through the real handler.</summary>
  [TestClass]
  public sealed class GetItemQueryTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task File_IsReadFromDisk() {
      var id = await _project.Add("src/main.cs", "one\r\ntwo\r\nthree\r\n");
      var page = await Get(id);

      Assert.AreEqual("main.cs", page.Name);
      Assert.AreEqual(nameof(AItemType.RelativeFileModel), page.Type);
      Assert.AreEqual("one\ntwo\nthree", page.Content);
      Assert.AreEqual((1, 3, 3), (page.StartLine, page.EndLine, page.TotalLines));
      Assert.IsNull(page.NextLine);
      Assert.IsNull(page.ContentNote);

      _project.Write("src/main.cs", "changed");       // no scan in between
      Assert.AreEqual("changed", (await Get(id)).Content);
    }

    [TestMethod]
    public async Task Folder_ListsItsChildren() {
      _project.Write("src/a.cs", "a");
      _project.Write("src/sub/b.cs", "b");
      _project.Write("src/sub/c.cs", "c");
      await _project.Scan();
      File.Delete(_project.Full("src/sub/c.cs"));
      await _project.Scan();

      var page = await Get(await _project.IdOf("src"));
      CollectionAssert.AreEqual(new[] { "a.cs", "sub" }, page.Nodes.Select(n => n.Name).ToArray());
      Assert.AreEqual(1, page.Nodes[1].NodeCount, "Archived children should not be counted.");
      Assert.AreEqual(2, page.TotalNodes);
      Assert.IsNull(page.NextNode);
      Assert.IsNull(page.Content);
    }

    /// <summary>Quotes, tabs and accents all grow when they become JSON, so a page can't just count characters.</summary>
    [TestMethod]
    public async Task LongFile_PagesWithoutLosingALine() {
      var lines = Enumerable.Range(1, 3000).Select(n => $"\t{n}: \"café\" <tag attr='x'>").ToArray();
      var id = await _project.Add("long.txt", string.Join("\r\n", lines));

      var read = new List<string>();
      int? next = 1;
      while (next != null) {
        var page = await Get(id, startLine: next.Value);
        Assert.AreEqual(next.Value, page.StartLine);
        read.AddRange(page.Content!.Split('\n'));
        Assert.IsTrue(page.NextLine == null || page.NextLine > next, "Paging went nowhere.");
        next = page.NextLine;
      }
      CollectionAssert.AreEqual(lines, read);
    }

    [TestMethod]
    public async Task BigFolder_PagesWithoutLosingANode() {
      for (var n = 0; n < 450; n++) _project.Write($"many/file{n:000}.txt", "x");
      await _project.Scan();
      var id = await _project.IdOf("many");

      var names = new List<string>();
      int? next = 1;
      while (next != null) {
        var page = await Get(id, startNode: next.Value);
        Assert.AreEqual(450, page.TotalNodes);
        names.AddRange(page.Nodes.Select(n => n.Name));
        Assert.IsTrue(page.NextNode == null || page.NextNode > next, "Paging went nowhere.");
        next = page.NextNode;
      }
      CollectionAssert.AreEqual(Enumerable.Range(0, 450).Select(n => $"file{n:000}.txt").ToArray(), names);
    }

    [TestMethod]
    public async Task OneHugeLine_IsCutAndSaysSo() {
      var id = await _project.Add("app.min.js", new string('x', 100_000) + "\nlast");
      var page = await Get(id);
      Assert.AreEqual(1, page.EndLine);
      Assert.AreEqual(2, page.NextLine);
      StringAssert.Contains(page.ContentNote, "100000");
      Assert.AreEqual("last", (await Get(id, startLine: 2)).Content);
    }

    [TestMethod]
    public async Task StartLinePastTheEnd_SaysHowLongTheFileIs() {
      var page = await Get(await _project.Add("a.txt", "one\ntwo"), startLine: 50);
      Assert.IsNull(page.Content);
      Assert.AreEqual(2, page.TotalLines);
      StringAssert.Contains(page.ContentNote, "2 lines");
    }

    [TestMethod]
    public async Task Encodings_AreRecognized() {
      Assert.AreEqual("select 'é'", (await Get(await _project.Add("ssms.sql", "select 'é'", Encoding.Unicode))).Content);
      Assert.AreEqual("é", (await Get(await _project.Add("bom.txt", "é", new UTF8Encoding(true)))).Content);
      Assert.AreEqual("é", (await Get(await _project.Add("old.pas", "é", Encoding.Latin1))).Content);

      var binary = await Get(await _project.Add("a.bin", "MZ\0\0"));
      Assert.IsNull(binary.Content);
      StringAssert.Contains(binary.ContentNote, "binary");
    }

    [TestMethod]
    public async Task ProtectedFile_IsListedButNotRead() {
      var page = await Get(await _project.Add(".env", "TOKEN=hunter2"));
      Assert.AreEqual(".env", page.Name);
      Assert.IsNull(page.Content);
      StringAssert.Contains(page.ContentNote, "protected");
    }

    /// <summary>An agent can create a file item with any path it likes. That must not let it read the file.</summary>
    [TestMethod]
    public async Task ItemPointingOutsideAProject_IsNotRead() {
      var outside = Path.Combine(Path.GetTempPath(), $"FootholdOutside-{Guid.NewGuid():N}.txt");
      File.WriteAllText(outside, "private");
      try {
        var page = await Get(await AddFileItem(outside, TestHost.Session.MachineId));
        Assert.IsNull(page.Content);
        StringAssert.Contains(page.ContentNote, "not inside a project folder");
      } finally {
        File.Delete(outside);
      }
    }

    [TestMethod]
    public async Task FileOnAnotherMachine_IsNotRead() {
      _project.Write("a.txt", "mine");
      var page = await Get(await AddFileItem(_project.Full("a.txt"), machineId: null));
      Assert.IsNull(page.Content);
      StringAssert.Contains(page.ContentNote, "machine");
    }

    [TestMethod]
    public async Task DeletedFile_SaysSo() {
      var id = await _project.Add("a.txt", "a");
      File.Delete(_project.Full("a.txt"));
      StringAssert.Contains((await Get(id)).ContentNote, "no longer on disk");
    }

    [TestMethod]
    public async Task UnknownItem_IsNull() => Assert.IsNull(await TestHost.Send(new GetItemQuery(int.MaxValue)));

    [TestMethod]
    public async Task StoredItem_ReturnsContentPropertiesAndNodesTogether() {
      var todo = await Create(AItemType.TodoModel, "Fix it", "step one\nstep two");
      await Create(AItemType.TodoAttemptModel, "Attempt 1", null, todo);

      var page = await Get(todo);
      Assert.AreEqual("step one\nstep two", page.Content);
      Assert.AreEqual("Attempt 1", page.Nodes.Single().Name);
      Assert.IsTrue(page.Properties.Any(p => p.Name == Cx.ItStatus));
    }

    [TestMethod]
    public async Task LongProperty_IsCutInTheListAndReadableByName() {
      var todo = await Create(AItemType.TodoAttemptModel, "Attempt", null);
      var lines = Enumerable.Range(1, 200).Select(n => $"line {n}").ToArray();
      await SetProperty(todo, Cx.ItResponse, string.Join("\n", lines));

      var listed = (await Get(todo)).Properties.Single(p => p.Name == Cx.ItResponse);
      Assert.IsTrue(listed.IsCut);

      var page = await Get(todo, property: Cx.ItResponse);
      CollectionAssert.AreEqual(lines, page.Content!.Split('\n'));
    }

    /// <summary>Covers every password property there is, so a new one is checked the moment it is added.</summary>
    [TestMethod]
    public async Task Secrets_NeverLeave() {
      const string secret = "hunter2-hunter2";
      var checkedCount = 0;
      foreach (var (type, defaults) in ItemPropertyDefaultsExt.DefaultProps) {
        foreach (var name in defaults.Where(d => d.EditorTypeId == (int)AEditorType.Password).Select(d => d.Key)) {
          var id = await Create(type, $"Secret {type}", null);
          await SetProperty(id, name, secret);
          await Check();
          await SetProperty(id, name, secret, (int)AEditorType.String);    // relabelled as plain text
          await Check();
          checkedCount++;

          async Task Check() {
            var page = await Get(id);
            var listed = page.Properties.Single(p => p.Name == name);
            Assert.IsTrue(listed.IsSecret && listed.HasValue, $"{type}.{name}");
            var byName = await Get(id, property: name);
            Assert.IsFalse(JsonSerializer.Serialize(new[] { page, byName }).Contains(secret), $"{type}.{name} leaked.");
          }
        }
      }
      Assert.IsTrue(checkedCount > 0, "No password properties found, so nothing was checked.");
    }

    /// <summary>Every page any test reads also has to fit in a response.</summary>
    private static async Task<ItemPageDto> Get(int id, int startLine = 1, int startNode = 1, string? property = null) {
      var page = await TestHost.Send(new GetItemQuery(id, startLine, startNode, property));
      Assert.IsNotNull(page);
      var size = JsonSerializer.Serialize(page).Length;
      Assert.IsTrue(size <= Cx.resultMcpMaxCharLength, $"The page is {size} characters.");
      return page;
    }

    private static async Task<int> Create(AItemType type, string name, string? content, int? parentId = null) =>
      (await TestHost.Send(new CreateItemCommand(
        parentId ?? TestHost.Session.MachineId, (int)type, name, null, content, TestHost.Session.MachineId)))!.Id;

    private async Task<int> AddFileItem(string path, int? machineId) =>
      (await TestHost.Send(new CreateItemCommand(
        _project.ProjectId, (int)AItemType.RelativeFileModel, Path.GetFileName(path), path, null, machineId)))!.Id;

    private static async Task SetProperty(int itemId, string name, string value, int? editorTypeId = null) {
      var property = (await TestHost.Load(itemId)).Properties.Single(p => p.Name == name);
      await TestHost.Send(new AddUpdateItemPropertyCommand(
        property.Id, itemId, name, value, PropertyEditorTypeId: editorTypeId));
    }
  }
}
