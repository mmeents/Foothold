using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Surveys;
using Foothold.Core.Service;
using FootholdApp.Extensions;
using FootholdApp.Models;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;

namespace FootholdApp.Components {

  /// <summary>
  /// The Html tab: the selected item as a page. ItemHtml makes the pages, and an .html file is shown as it is. Scripts
  /// are off and nothing is loaded from the web, because selecting a file is enough to show it. The browser starts the
  /// first time the tab is opened, and pages are only made while it is open.
  /// </summary>
  public sealed class ItemHtmlView {
    private readonly WebView2 _web;
    private readonly TabControl _tabs;
    private readonly TabPage _page;
    private readonly TreeView _tv;
    private readonly ItemTreeSync _tree;
    private readonly Func<string> _editorText;
    private readonly Action<string> _log;

    private ItemNode? _node;
    private string? _problem;          // why there is no text to show
    private bool _isLocal;
    private string? _shown;            // the page or address on screen, so that coming back to the tab keeps its scroll position
    private string? _root;             // the folder that ItemHtml.Host stands for now
    private int _turn;                 // counts the calls, so that an older one can tell it is late
    private bool _starting;
    private bool _failed;

    /// <param name="editorText">What the Content tab holds, so edits show here before they are saved.</param>
    public ItemHtmlView(WebView2 web, TabControl tabs, TabPage page, TreeView tv, ItemTreeSync tree, Func<string> editorText, Action<string> log) {
      _web = web;
      _tabs = tabs;
      _page = page;
      _tv = tv;
      _tree = tree;
      _editorText = editorText;
      _log = log;
      _tabs.SelectedIndexChanged += (_, _) => _ = RenderAsync();
    }

    /// <param name="problem">Why a file has no text, or null when the editor has it.</param>
    /// <param name="isLocal">False for a file on another machine.</param>
    public void Show(ItemNode node, string? problem, bool isLocal) {
      _node = node;
      _problem = problem;
      _isLocal = isLocal;
      _ = RenderAsync();
    }

    /// <summary>After a save, or when something below the item changed. The same page stays where it is.</summary>
    public void Refresh() => _ = RenderAsync();

    private async Task RenderAsync() {
      _turn++;
      if (_node?.Item == null || _tabs.SelectedTab != _page || _starting || _failed) return;
      try {
        if (_web.CoreWebView2 == null) await StartAsync();
        if (_node?.Item is { ItemTypeId: (int)AItemType.SurveyModel } survey) await RenderSurveyAsync(survey.Id);
        else Render();                 // whatever is selected by now
      } catch (Exception ex) {
        if (_web.CoreWebView2 == null) _failed = true;     // or it would say so at every click
        _log($"Html tab: {ex.Message}");
      }
    }

    private async Task RenderSurveyAsync(int surveyId) {
      var turn = _turn;
      string html;
      try {
        html = ItemHtml.FromSurvey(await AppExts.Send(new GetSurveyResultsQuery(surveyId, ForApp: true)));
      } catch (Exception ex) {
        html = ItemHtml.FromMessage(ex.Message);
      }
      if (turn == _turn) ShowPage(html);     // or something else was selected meanwhile
    }

    private void Render() {
      if (_node?.Item is not { } item) return;
      if ((AItemType)item.ItemTypeId != AItemType.RelativeFileModel) {
        ShowPage(ItemHtml.FromItem(item, item.Content));
        return;
      }

      var view = ItemHtml.ViewOf(item.FilePath);
      var root = _isLocal ? ProjectOf(_node)?.Item?.FilePath : null;
      var url = Directory.Exists(root) ? ItemHtml.UrlOf(root, item.FilePath) : null;
      if (url != null && root != _root) {
        _web.CoreWebView2.SetVirtualHostNameToFolderMapping(ItemHtml.Host, root!, CoreWebView2HostResourceAccessKind.DenyCors);
        _root = root;
        _shown = null;                 // the same address can be another file now
      }
      // With the time it was written, or a changed file would come from the browser's cache.
      var version = url != null && File.Exists(item.FilePath) ? $"{url}?v={File.GetLastWriteTimeUtc(item.FilePath).Ticks}" : null;

      if (view == FileView.Image && version != null) ShowPage(ItemHtml.FromImage(version));
      else if (_problem != null) ShowPage(ItemHtml.FromMessage(_problem));
      else if (view == FileView.Html && version != null) {
        if (_shown == version) return;
        _shown = version;
        _web.CoreWebView2.Navigate(version);
      } else if (view == FileView.Markdown) ShowPage(ItemHtml.FromMarkdown(_editorText(), url));
      else ShowPage(ItemHtml.FromText(_editorText()));
    }

    private void ShowPage(string html) {
      if (_shown == html) return;
      _shown = html;
      _web.CoreWebView2.NavigateToString(html);
    }

    private async Task StartAsync() {
      _starting = true;
      try {
        // By default the browser keeps its data beside the exe, which can be a folder that can't be written to.
        var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppPathExt.CommonAppPath, "webview"));
        await _web.EnsureCoreWebView2Async(env);
        var core = _web.CoreWebView2;
        core.Settings.IsScriptEnabled = false;
        core.NavigationStarting += Core_NavigationStarting;
        core.NewWindowRequested += (_, e) => {
          e.Handled = true;
          if (e.IsUserInitiated) Follow(e.Uri);
        };
        core.DownloadStarting += (_, e) => e.Cancel = true;
        // ItemHtml's own pages ask for nothing from the web, but an .html file can.
        core.AddWebResourceRequestedFilter("http://*", CoreWebView2WebResourceContext.All);
        core.AddWebResourceRequestedFilter("https://*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += (_, e) => {
          if (!IsInProject(e.Request.Uri)) e.Response = env.CreateWebResourceResponse(null, 403, "Blocked", "");
        };
      } finally {
        _starting = false;
      }
    }

    #region Links
    private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e) {
      if (e.Uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || e.Uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) return;   // NavigateToString
      if (!e.IsUserInitiated && IsInProject(e.Uri)) return;      // our own Navigate
      e.Cancel = true;
      if (e.IsUserInitiated) Follow(e.Uri);
    }

    private static bool IsInProject(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Host == ItemHtml.Host;

    // A link to a file of the project selects it in the tree, and one to a site opens in the default browser.
    private void Follow(string url) {
      if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
      if (uri.Host == ItemHtml.Host) {
        _tv.BeginInvoke(() => { _ = SelectAsync(uri); });        // not inside the browser's event, because it can ask to save
        return;
      }
      if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return;     // others can start programs
      try {
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
      } catch (Exception ex) {
        _log($"Could not open {uri.AbsoluteUri}: {ex.Message}");
      }
    }

    private async Task SelectAsync(Uri uri) {
      try {
        var names = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString);
        var node = _node == null ? null : ProjectOf(_node);
        foreach (var name in names) {
          if (node == null) break;
          await _tree.ExpandAsync(node);
          node = node.Nodes.OfType<ItemNode>().FirstOrDefault(n => n.Item != null && ((AItemType)n.Item.ItemTypeId).IsOnDisk()
            && string.Equals(n.Item.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        if (node?.TreeView == null) _log($"{Uri.UnescapeDataString(uri.AbsolutePath)} is not in the tree.");
        else _tv.SelectedNode = node;
      } catch (Exception ex) {
        _log($"Html tab: {ex.Message}");
      }
    }

    private static ItemNode? ProjectOf(ItemNode node) {
      for (TreeNode? n = node; n != null; n = n.Parent)
        if (n is ItemNode { Item: { } item } project && item.ItemTypeId == (int)AItemType.ProjectFolderModel) return project;
      return null;
    }
    #endregion
  }
}
