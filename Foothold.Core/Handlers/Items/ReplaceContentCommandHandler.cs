using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;

namespace Foothold.Core.Handlers.Items {

  /// <summary>Replaces text that occurs exactly once in an item's content.</summary>
  /// <param name="ExpectedHash">Optional: a match that is still there once is safe to replace by itself.</param>
  public record ReplaceContentCommand(int ItemId, string? OldText, string? NewText, string? ExpectedHash = null)
    : IMcpRequest, IRequest<EditResultDto>;

  public class ReplaceContentCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<ReplaceContentCommand, EditResultDto> {

    public async Task<EditResultDto> Handle(ReplaceContentCommand request, CancellationToken cancellationToken) {
      if (string.IsNullOrEmpty(request.OldText)) throw new ArgumentException("oldText is empty.");
      // MCPSharp sends an empty string for a parameter the agent forgot, so empty can't mean delete.
      if (string.IsNullOrEmpty(request.NewText))
        throw new ArgumentException("newText is empty. To remove text, put a neighbouring line in oldText and keep that line in newText.");

      var oldText = TextFileWriter.ToLf(request.OldText);
      var newText = TextFileWriter.ToLf(request.NewText);
      return await context.EditContent(request.ItemId, session, ACmd.CmdReplaceContent, request.ExpectedHash, mustHaveRead: false,
        text => Replace(text, oldText, newText), cancellationToken);
    }

    private static TextEdit Replace(string text, string oldText, string newText) {
      string? note = null;
      var found = Find(text, oldText);
      if (found.Count == 0) {
        // Models often swap straight quotes for curly ones. Loose keeps the length, so positions still fit.
        found = Find(Loose(text), Loose(oldText));
        if (found.Count > 0) note = "Matched only after treating curly and straight quotes, dashes and spaces as the same.";
      }
      if (found.Count == 0)
        throw new InvalidOperationException("oldText was not found. Read the lines again with getItem and copy them exactly.");
      if (found.Count > 1) {
        var at = string.Join(", ", found.Take(5).Select(i => text.AsSpan(0, i).Count('\n') + 1));
        throw new InvalidOperationException($"oldText was found {found.Count} times, on lines {at}{(found.Count > 5 ? "..." : "")}. " +
          "Include more of the lines around it, so it fits only one place.");
      }

      var start = found[0];
      var updated = text[..start] + newText + text[(start + oldText.Length)..];
      if (updated == text) note = "newText is what was already there, so nothing changed.";
      return new TextEdit(updated, start, newText.Length, note);
    }

    private static List<int> Find(string text, string part) {
      var found = new List<int>();
      for (var at = text.IndexOf(part, StringComparison.Ordinal); at >= 0;
           at = text.IndexOf(part, at + 1, StringComparison.Ordinal)) found.Add(at);
      return found;
    }

    private static string Loose(string text) => string.Create(text.Length, text, (chars, source) => {
      for (var i = 0; i < chars.Length; i++) {
        chars[i] = source[i] switch {
          '\u2018' or '\u2019' or '\u201A' or '\u2032' => '\'',
          '\u201C' or '\u201D' or '\u201E' or '\u2033' => '"',
          '\u2010' or '\u2011' or '\u2013' or '\u2014' or '\u2212' => '-',
          '\u00A0' or '\u2007' or '\u202F' => ' ',
          var c => c
        };
      }
    });
  }
}
