using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Models;
using Foothold.Core.Service;

namespace Foothold.Tests.Service {

  [TestClass]
  public sealed class ItemHtmlTests {

    [TestMethod]
    public void Markdown_HasWhatOurDocumentsUse() {
      var html = ItemHtml.FromMarkdown("# Getting started\n\n| A | B |\n|---|---|\n| 1 | `two` |\n\n- [x] done\n\n```csharp\nif (a < b) { }\n```\n");
      StringAssert.Contains(html, "<h1 id=\"getting-started\">Getting started</h1>");
      StringAssert.Contains(html, "<td><code>two</code></td>");
      StringAssert.Contains(html, "type=\"checkbox\"");
      StringAssert.Contains(html, "if (a &lt; b) { }");
    }

    [TestMethod]
    public void Links_StartFromWhereTheFileIs() {
      var root = Path.Combine(Path.GetTempPath(), "My project");
      var url = ItemHtml.UrlOf(root, Path.Combine(root, "docs", "a b.md"));
      Assert.AreEqual("https://project.example/docs/a%20b.md", url);
      Assert.IsNull(ItemHtml.UrlOf(root, Path.Combine(Path.GetTempPath(), "elsewhere.md")));

      var html = ItemHtml.FromMarkdown("![x](img/x.png) ![y](../y.png) [top](#top) [web](https://github.com/a) [other](B.md)", url);
      foreach (var expected in new[] { "src=\"https://project.example/docs/img/x.png\"", "src=\"https://project.example/y.png\"",
          "href=\"#top\"", "href=\"https://github.com/a\"", "href=\"https://project.example/docs/B.md\"" })
        StringAssert.Contains(html, expected);
    }

    /// <summary>Scripts are off in the viewer as well. This is the other half: nothing may be loaded from elsewhere.</summary>
    [TestMethod]
    public void EveryPage_MayOnlyLoadTheProjectsImages() {
      var item = new ItemDto { Id = 1, Name = "a", ItemTypeId = (int)AItemType.TodoModel };
      foreach (var html in new[] { ItemHtml.FromMarkdown("a"), ItemHtml.FromText("a"), ItemHtml.FromMessage("a"), ItemHtml.FromImage("a"), ItemHtml.FromItem(item, "a") })
        StringAssert.Contains(html, "default-src 'none'; img-src https://project.example data:; style-src 'unsafe-inline'");
      StringAssert.Contains(ItemHtml.FromText("<script>x</script>"), "&lt;script&gt;x&lt;/script&gt;");
    }

    [TestMethod]
    public void Item_ShowsItsNotesPropertiesAndChildrenButNoPassword() {
      var item = new ItemDto {
        Id = 7, Name = "Tom & <b>", ItemTypeId = (int)AItemType.TodoModel,
        Properties = [
          new ItemPropertyDto { Name = Cx.ItStatus, Value = ((int)AItemType.TodoInProgress).ToString(), ReferenceItemTypeId = (int)AItemType.TodoStatuses },
          new ItemPropertyDto { Name = Cx.ItApiToken, Value = "hidden-value", EditorTypeId = (int)AEditorType.Password }],
        Children = [
          new ItemDto { Id = 8, Name = "Take 1", ItemTypeId = (int)AItemType.TodoAttemptModel },
          new ItemDto { Id = 9, Name = "Take 0", ItemTypeId = (int)AItemType.TodoAttemptModel, IsArchived = true }]
      };
      var html = ItemHtml.FromItem(item, "Some **notes**");
      foreach (var expected in new[] { "Tom &amp; &lt;b&gt;", "22 TodoInProgress", "******", "<strong>notes</strong>", "1 below it", "Take 1" })
        StringAssert.Contains(html, expected);
      foreach (var hidden in new[] { "hidden-value", "Take 0" }) Assert.IsFalse(html.Contains(hidden), hidden);
    }

    [TestMethod]
    public void LongText_FitsTheViewer() {
      const int limit = 2 * 1024 * 1024;
      Assert.IsTrue(ItemHtml.FromText(new string('<', 5_000_000)).Length < limit);
      Assert.IsTrue(ItemHtml.FromMarkdown(new string('a', 5_000_000)).Length < limit);
    }

    [TestMethod]
    public void FileView_GoesByExtension() {
      Assert.AreEqual((FileView.Markdown, FileView.Html, FileView.Image, FileView.Text, FileView.Text),
        (ItemHtml.ViewOf("README.MD"), ItemHtml.ViewOf("a.htm"), ItemHtml.ViewOf("a.png"), ItemHtml.ViewOf("a.cs"), ItemHtml.ViewOf("LICENSE")));
    }
  }
}
