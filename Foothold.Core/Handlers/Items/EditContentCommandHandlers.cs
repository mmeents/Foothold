using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;

namespace Foothold.Core.Handlers.Items {

  /// <summary>Adds lines after the last one.</summary>
  /// <param name="ExpectedHash">Optional: adding to the end is safe whatever changed above it.</param>
  public record AppendItemContentCommand(int ItemId, string? Text, string? ExpectedHash = null)
    : IMcpRequest, IRequest<EditResultDto>;

  /// <summary>Removes StartLine to EndLine, both included, and nothing else.</summary>
  /// <param name="EndLine">0 removes just StartLine: MCPSharp sends 0 for a parameter the agent left out.</param>
  /// <param name="ExpectedHash">Needed, because line numbers move with every edit.</param>
  public record DeleteItemContentLinesCommand(int ItemId, int StartLine, int EndLine, string? ExpectedHash)
    : IMcpRequest, IRequest<EditResultDto>;

  /// <summary>Replaces everything.</summary>
  /// <param name="ExpectedHash">Needed, unless the item is empty.</param>
  public record UpdateItemContentCommand(int ItemId, string? Text, string? ExpectedHash)
    : IMcpRequest, IRequest<EditResultDto>;

  public class AppendItemContentCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<AppendItemContentCommand, EditResultDto> {

    public async Task<EditResultDto> Handle(AppendItemContentCommand request, CancellationToken cancellationToken) {
      if (string.IsNullOrEmpty(request.Text)) throw new ArgumentException("text is empty.");
      var added = TextFileWriter.ToLf(request.Text);

      return await context.EditContent(request.ItemId, session, ACmd.CmdAppendItemContent, request.ExpectedHash, mustHaveRead: false, text => {
        var before = text.Length == 0 || text.EndsWith('\n') ? "" : "\n";
        var after = text.EndsWith('\n') && !added.EndsWith('\n') ? "\n" : "";     // a file that ended in a line break still does
        return new TextEdit(text + before + added + after, text.Length + before.Length, added.Length);
      }, cancellationToken);
    }
  }

  public class DeleteItemContentLinesCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<DeleteItemContentLinesCommand, EditResultDto> {

    public async Task<EditResultDto> Handle(DeleteItemContentLinesCommand request, CancellationToken cancellationToken) {
      var first = request.StartLine;
      var last = request.EndLine == 0 ? first : request.EndLine;

      return await context.EditContent(request.ItemId, session, ACmd.CmdDeleteItemContentLines, request.ExpectedHash, mustHaveRead: true, text => {
        var total = PageBudget.SplitLines(text).Count;
        if (first < 1 || last < first || last > total)
          throw new ArgumentException($"Lines {first} to {last} can't be deleted: the content has lines 1 to {total}.");

        var start = StartOf(text, first);
        var end = StartOf(text, last + 1);
        // Without its last line, a text that didn't end in a line break shouldn't either.
        if (end == text.Length && start > 0 && !text.EndsWith('\n')) start--;
        var count = last - first + 1;
        return new TextEdit(text.Remove(start, end - start), start, 0, $"Deleted {count} {(count == 1 ? "line" : "lines")}.");
      }, cancellationToken);
    }

    private static int StartOf(string text, int line) {
      var at = 0;
      for (var n = 1; n < line; n++) {
        var end = text.IndexOf('\n', at);
        if (end < 0) return text.Length;
        at = end + 1;
      }
      return at;
    }
  }

  public class UpdateItemContentCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<UpdateItemContentCommand, EditResultDto> {

    public async Task<EditResultDto> Handle(UpdateItemContentCommand request, CancellationToken cancellationToken) {
      // MCPSharp sends an empty string for a parameter the agent forgot, so empty can't mean "clear it".
      if (string.IsNullOrEmpty(request.Text)) throw new ArgumentException("text is empty. To clear an item, delete its lines.");
      var updated = TextFileWriter.ToLf(request.Text);

      return await context.EditContent(request.ItemId, session, ACmd.CmdUpdateItemContent, request.ExpectedHash, mustHaveRead: true, text => {
        if (text.EndsWith('\n') && !updated.EndsWith('\n')) updated += "\n";
        return new TextEdit(updated, 0, updated.Length);
      }, cancellationToken);
    }
  }
}
