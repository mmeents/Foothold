using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Surveys;
using Foothold.Core.Models;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Net;
using System.Text;

namespace Foothold.Core.Service {

  public enum FileView { Text, Markdown, Html, Image }

  /// <summary>
  /// The pages that the app's Html tab shows. They hold no scripts, and may load nothing but styles of their own and
  /// images from the project, because a file can come from anywhere and is shown as soon as it is selected.
  /// </summary>
  public static class ItemHtml {
    /// <summary>The app serves the project's folder under this name. example is reserved, so it is never a real site.</summary>
    public const string Host = "project.example";

    public const int MaxChars = 300_000;      // the viewer takes 2 MB, and escaping makes a text longer

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
      .UseAutoIdentifiers(AutoIdentifierOptions.GitHub).UsePipeTables().UseTaskLists().UseAutoLinks()
      .UseEmphasisExtras().UseFootnotes().Build();

    public static FileView ViewOf(string? fileName) => Path.GetExtension(fileName)?.ToLowerInvariant() switch {
      ".md" or ".markdown" or ".pdf" => FileView.Markdown,      // a pdf's text was written as markdown
      ".html" or ".htm" => FileView.Html,
      ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" or ".svg" or ".ico" => FileView.Image,
      _ => FileView.Text
    };

    /// <summary>Where a file is on Host, or null when it isn't in the project's folder.</summary>
    public static string? UrlOf(string? root, string? path) {
      if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(path) || !ScanFilter.IsUnder(path, root)) return null;
      var parts = Path.GetRelativePath(root, path).Split('\\', '/').Select(Uri.EscapeDataString);
      return $"https://{Host}/{string.Join('/', parts)}";
    }

    /// <param name="url">Of the file itself, for the images and links that start from where it is. Null leaves those as they are.</param>
    public static string FromMarkdown(string text, string? url = null) => Page(MarkdownBody(text, url));

    /// <summary>A text as it is, such as code.</summary>
    public static string FromText(string text) => Page(Plain(text));

    public static string FromImage(string url) => Page($"<img src=\"{WebUtility.HtmlEncode(url)}\">");

    public static string FromMessage(string message) => Page($"<p>{WebUtility.HtmlEncode(message)}</p>");

    /// <summary>What an item that lives in the database is about: its notes, its properties and what is below it.</summary>
    /// <param name="content">Its notes, as they are in the editor now.</param>
    public static string FromItem(ItemDto item, string? content) {
      var type = (AItemType)item.ItemTypeId;
      var html = new StringBuilder($"<h1>{Encode(item.Name)}</h1>\n<p class=\"sub\">{item.Id} {type}{(item.FilePath == null ? "" : $" in {Encode(item.FilePath)}")}</p>\n");

      if (item.Properties.Count > 0) {
        html.Append("<table>\n");
        foreach (var p in item.Properties.OrderByDescending(p => p.Rank)) html.Append($"<tr><th>{Encode(p.Name)}</th><td>{ValueOf(p)}</td></tr>\n");
        html.Append("</table>\n");
      }
      // A test result holds what dotnet printed, which isn't Markdown.
      if (!string.IsNullOrWhiteSpace(content)) html.Append(type == AItemType.TestResultModel ? Plain(content) : MarkdownBody(content, null));

      var children = item.Children.Where(c => !c.IsArchived).ToList();
      if (children.Count > 0) {
        html.Append($"<h2>{children.Count} below it</h2>\n<ul>\n");
        foreach (var c in children) html.Append($"<li>{c.Id} {Encode(c.Name)} <span class=\"sub\">{(AItemType)c.ItemTypeId}</span></li>\n");
        html.Append("</ul>\n");
      }
      return Page(html.ToString());
    }

    /// <summary>A survey's outcome so far: what the surveyResults tool gives an agent. A draft only has its questions.</summary>
    public static string FromSurvey(SurveyResultsDto survey) {
      var isDraft = survey.Status == "Draft";
      var html = new StringBuilder($"<h1>{Encode(survey.Name)} <span class=\"sub\">{Encode(survey.Version)}</span></h1>\n");
      html.Append($"<p class=\"sub\">Survey {survey.SurveyId} · <b>{survey.Status}</b>{(survey.Partial ? " · partial results" : "")}</p>\n");
      if (!isDraft) {
        var s = survey.Submissions;
        html.Append($"<p>{s.Total} submissions: {s.Completed} completed");
        foreach (var (count, what) in new[] { (s.KnockedOut, "knocked out"), (s.InProgress, "in progress"), (s.Abandoned, "abandoned"), (s.Invalid, "invalid and left out") })
          if (count > 0) html.Append($", {count} {what}");
        html.Append("</p>\n");
      }
      if (survey.Note != null) html.Append($"<p class=\"sub\">{Encode(survey.Note)}</p>\n");

      foreach (var q in survey.Questions) {
        html.Append($"<h2>{Encode(q.Number)}. {Encode(q.Text)}</h2>\n<p class=\"sub\">{(q.Type == "OpenEnded" ? "Open ended" : "Choice")}{(q.Required ? " · required" : " · optional")}");
        if (!isDraft) html.Append($" · reached {q.Reached} · answered {q.Answered} · skipped {q.Skipped}");
        html.Append("</p>\n");
        if (q.Options is { Count: > 0 }) html.Append(OptionsOf(q, survey, isDraft));
        foreach (var t in q.Texts ?? [])
          html.Append($"<div class=\"answer\"><b>{Encode(t.AddedBy)}</b>{(t.Code == null ? "" : $" chose {Encode(t.Code)}")} <span class=\"sub\">{t.ResponseId}</span><div>{Encode(t.Text)}</div></div>\n");
      }

      if (!isDraft && survey.Scores is { Count: > 0 }) {
        html.Append("<h2>Scores</h2>\n<table>\n<tr><th>Model</th><th>Total</th><th>Status</th><th>Submission</th></tr>\n");
        foreach (var s in survey.Scores) html.Append($"<tr><td>{Encode(s.AddedBy)}</td><td>{s.Total}</td><td>{s.Status}</td><td>{s.SubmissionId}</td></tr>\n");
        html.Append("</table>\n");
      }
      return Page(html.ToString());
    }

    private static string OptionsOf(QuestionResultDto question, SurveyResultsDto survey, bool isDraft) {
      var html = new StringBuilder("<table>\n");
      foreach (var o in question.Options!) {
        var next = survey.Questions.FirstOrDefault(q => q.Id == o.NextQuestionId);
        var route = o.EndsSurvey == true ? "→ ends the survey" : next == null ? "" : $"→ question {Encode(next.Number)}";
        html.Append($"<tr><th>{Encode(o.Code)}</th><td>{Encode(o.Text)}{(o.Score is null or 0 ? "" : $" <span class=\"sub\">({o.Score:+#;-#})</span>")}{(route.Length == 0 ? "" : $" <span class=\"sub\">{route}</span>")}</td>");
        if (!isDraft) {
          var percent = question.Reached == 0 ? 0 : (int)Math.Round(100.0 * o.Count / question.Reached);
          var models = o.ByModel == null ? "" : string.Join(", ", o.ByModel.Select(m => Encode(m.Key) + (m.Value > 1 ? $" ×{m.Value}" : "")));
          html.Append($"<td><div class=\"bar\"><div style=\"width: {percent}%\"></div></div></td><td>{o.Count} <span class=\"sub\">{percent}%</span></td><td>{models}</td>");
        }
        html.Append("</tr>\n");
      }
      return html.Append("</table>\n").ToString();
    }

    private static string ValueOf(ItemPropertyDto property) {
      var value = property.Value ?? "";
      if (value.Length == 0) return "";
      if (property.EditorTypeId == (int)AEditorType.Password) return "******";
      // Statuses are stored as the id of a type, whose name says more.
      if (property.ReferenceItemTypeId is int group && group != (int)AItemType.McpCommands && AItemTypeExtensions.GetLookupTypes().Contains((AItemType)group)
          && int.TryParse(value, out var id) && Enum.IsDefined((AItemType)id)) return $"{id} {(AItemType)id}";
      return value.Contains('\n') ? Plain(value) : Encode(value);
    }

    private static string MarkdownBody(string text, string? url) {
      var document = Markdown.Parse(Cut(text), Pipeline);
      if (url != null) {
        var from = new Uri(url);
        foreach (var link in document.Descendants<LinkInline>()) {
          // One to a heading on the same page starts with #.
          if (string.IsNullOrEmpty(link.Url) || link.Url[0] == '#' || Uri.TryCreate(link.Url, UriKind.Absolute, out _)) continue;
          if (Uri.TryCreate(from, link.Url, out var full)) link.Url = full.AbsoluteUri;
        }
      }
      return document.ToHtml(Pipeline);
    }

    private static string Plain(string text) => $"<pre><code>{Encode(Cut(text))}</code></pre>\n";

    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    private static string Cut(string text) => text.Length <= MaxChars ? text
      : text[..MaxChars] + "\n\n(The rest is left out here. The Content tab has all of it.)";

    private static string Page(string body) => $$"""
      <!DOCTYPE html>
      <html>
      <head>
      <meta charset="utf-8">
      <meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src https://{{Host}} data:; style-src 'unsafe-inline'">
      <style>
        body { background: #fff; color: #1e1e1e; font: 14px/1.5 "Segoe UI", sans-serif; margin: 0; padding: 1rem 1.5rem; }
        h1, h2, h3 { color: #2c2c2c; margin: 1.2em 0 0.5em; }
        h1:first-child { margin-top: 0; }
        h2 { border-bottom: 1px solid #ddd; padding-bottom: 4px; }
        table { border-collapse: collapse; margin: 0.8em 0; }
        td, th { border: 1px solid #ccc; padding: 6px 10px; text-align: left; vertical-align: top; }
        th { background: #f0f0f0; font-weight: 600; }
        code { background: #f4f4f4; border-radius: 3px; font: 13px Consolas, monospace; padding: 2px 5px; }
        pre { background: #f4f4f4; border-radius: 4px; margin: 0.8em 0; overflow-x: auto; padding: 0.8rem; }
        pre code { background: none; padding: 0; }
        td pre { margin: 0; white-space: pre-wrap; }
        blockquote { border-left: 4px solid #ddd; color: #555; margin: 0.8em 0; padding: 0 1em; }
        hr { border: none; border-top: 1px solid #e0e0e0; margin: 1.2em 0; }
        img { max-width: 100%; }
        .sub { color: #777; font-weight: normal; }
        .bar { background: #eee; height: 12px; margin-top: 4px; width: 140px; }
        .bar div { background: #3b78c3; height: 100%; }
        .answer { border-left: 3px solid #ddd; margin: 0.8em 0; padding-left: 0.8em; }
        .answer div { white-space: pre-wrap; }
      </style>
      </head>
      <body>
      {{body}}
      </body>
      </html>
      """;
  }
}
