using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace Foothold.Core.Handlers.Items {

  /// <summary>
  /// Finds the lines that have a text, taken literally. Files are read from disk, so an edit made a moment ago
  /// counts. Without InItemId the notes of items in the database are searched too.
  /// </summary>
  /// <param name="InItemId">A project folder, a folder or a single file. 0 for everything on this machine.</param>
  /// <param name="NameContains">Only items with this in their name, such as .cs</param>
  /// <param name="MaxResults">Items, not lines. Up to 100. 0 means 20: MCPSharp sends 0 for what the agent left out.</param>
  /// <param name="Start">First matching item to return, counted from 1.</param>
  public record SearchContentQuery(string? Text, int InItemId = 0, string? NameContains = null, bool MatchCase = false,
    int MaxResults = 0, int Start = 1) : IMcpRequest, IRequest<ContentHitsDto>;

  public class SearchContentQueryHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<SearchContentQuery, ContentHitsDto> {

    private const int Reserve = 2000;             // room for the tool's envelope, as in ItemPageExt
    private const int MaxBytes = 2 * 1024 * 1024; // bigger than any source file: data, or something generated
    private const int LinesPerItem = 10;
    private const int LinesInOneFile = 50;
    private const int LineLength = 200;
    private const int BeforeMatch = 60;

    private sealed record Candidate(int Id, string Name, string FilePath, long? SizeInBytes);

    public async Task<ContentHitsDto> Handle(SearchContentQuery request, CancellationToken cancellationToken) {
      var text = request.Text ?? "";
      if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("text is empty.");
      if (text.Contains('\n') || text.Contains('\r')) throw new ArgumentException("Search for part of one line. text has a line break in it.");
      var comparison = request.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
      var name = request.NameContains?.Trim() ?? "";

      var (files, isOneFile) = await FindFiles(request.InItemId, name, cancellationToken);
      var maxLines = isOneFile ? LinesInOneFile : LinesPerItem;
      var (hits, tooBig) = await ReadFiles(files, text, comparison, maxLines, cancellationToken);
      if (request.InItemId == 0) hits.AddRange(await FindNotes(text, name, comparison, maxLines, cancellationToken));

      return ToPage(hits, tooBig, Math.Max(request.Start, 1), request.MaxResults <= 0 ? 20 : Math.Min(request.MaxResults, 100));
    }

    private async Task<(List<Candidate> Files, bool IsOneFile)> FindFiles(int inItemId, string name, CancellationToken cancellationToken) {
      var files = context.Items.AsNoTracking()
        .Where(i => i.MachineId == session.MachineId && !i.IsArchived && i.FilePath != null
          && i.ItemTypeId == (int)AItemType.RelativeFileModel);
      var isOneFile = false;

      if (inItemId != 0) {
        var scope = await context.Items.AsNoTracking()
          .Where(i => i.Id == inItemId && !i.IsArchived)
          .Select(i => new { i.ItemTypeId, i.MachineId, i.FilePath, Type = i.ItemType.Name })
          .FirstOrDefaultAsync(cancellationToken)
          ?? throw new InvalidOperationException($"Item {inItemId} was not found.");
        isOneFile = scope.ItemTypeId == (int)AItemType.RelativeFileModel;
        if (!isOneFile && scope.ItemTypeId is not ((int)AItemType.ProjectFolderModel or (int)AItemType.RelativeFolderModel))
          throw new InvalidOperationException($"Item {inItemId} is a {scope.Type}. Search in a project folder, a folder or a file, or leave inItemId out.");
        if (scope.MachineId != session.MachineId || string.IsNullOrWhiteSpace(scope.FilePath))
          throw new InvalidOperationException($"Item {inItemId} is not on this machine.");

        if (isOneFile) {
          files = files.Where(i => i.Id == inItemId);
        } else {
          var prefix = ScanFilter.AsPrefix(scope.FilePath);
          files = files.Where(i => i.FilePath!.StartsWith(prefix));
        }
      }
      if (name.Length > 0) files = files.Where(i => i.Name.Contains(name));

      var found = await files.OrderBy(i => i.FilePath).ThenBy(i => i.Id)
        .Select(i => new Candidate(i.Id, i.Name, i.FilePath!, i.SizeInBytes))
        .ToListAsync(cancellationToken);
      return (found, isOneFile);
    }

    private async Task<(List<ContentHitDto> Hits, int TooBig)> ReadFiles(List<Candidate> files, string text,
        StringComparison comparison, int maxLines, CancellationToken cancellationToken) {

      var roots = await context.Items.AsNoTracking()
        .Where(i => i.MachineId == session.MachineId && !i.IsArchived && i.FilePath != null
          && i.ItemTypeId == (int)AItemType.ProjectFolderModel)
        .Select(i => i.FilePath!)
        .ToListAsync(cancellationToken);

      var found = new ConcurrentDictionary<int, ContentHitDto>();
      var tooBig = 0;
      var options = new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = cancellationToken };
      await Parallel.ForEachAsync(files, options, async (file, ct) => {
        if (file.SizeInBytes > MaxBytes) {
          Interlocked.Increment(ref tooBig);
          return;
        }
        if (FileGuard.WhyBlocked(file.FilePath, roots) != null) return;      // or a search could guess at a secret
        var (content, _) = await TextFileReader.ReadAsync(file.FilePath, ct);
        if (content == null) return;                                         // binary, or gone since the last scan
        if (Find(content, text, comparison, maxLines) is not { } hit) return;
        hit.Id = file.Id;
        hit.Name = file.Name;
        hit.FilePath = file.FilePath;
        found[file.Id] = hit;
      });
      return (files.Where(f => found.ContainsKey(f.Id)).Select(f => found[f.Id]).ToList(), tooBig);
    }

    private async Task<List<ContentHitDto>> FindNotes(string text, string name, StringComparison comparison, int maxLines,
        CancellationToken cancellationToken) {

      var query = context.Items.AsNoTracking()
        .Where(i => !i.IsArchived && i.ItemTypeId != (int)AItemType.RelativeFileModel
          && i.Content != null && i.Content.Contains(text));
      if (name.Length > 0) query = query.Where(i => i.Name.Contains(name));
      var rows = await query.OrderBy(i => i.Id)
        .Select(i => new { i.Id, i.Name, i.Content })
        .ToListAsync(cancellationToken);

      var hits = new List<ContentHitDto>();
      foreach (var row in rows) {
        if (Find(row.Content!, text, comparison, maxLines) is not { } hit) continue;   // SQL Server ignores case
        hit.Id = row.Id;
        hit.Name = row.Name;
        hits.Add(hit);
      }
      return hits;
    }

    private static ContentHitDto? Find(string content, string text, StringComparison comparison, int maxLines) {
      if (!content.Contains(text, comparison)) return null;
      var hit = new ContentHitDto();
      var number = 0;
      foreach (var line in PageBudget.SplitLines(content)) {
        number++;
        var at = line.IndexOf(text, comparison);
        if (at < 0) continue;
        hit.LineCount++;
        if (hit.Lines.Count < maxLines) hit.Lines.Add(new ContentLineDto(number, Shorten(line, at)));
      }
      return hit.LineCount > 0 ? hit : null;
    }

    private static string Shorten(string line, int at) {
      if (line.Length <= LineLength) return line;
      var from = Math.Max(at - BeforeMatch, 0);
      var part = PageBudget.Cut(line[from..], LineLength);
      return (from > 0 ? "..." : "") + part + (from + part.Length < line.Length ? "..." : "");
    }

    private static ContentHitsDto ToPage(List<ContentHitDto> hits, int tooBig, int start, int max) {
      var budget = new PageBudget(Cx.resultMcpMaxCharLength - Reserve);
      var items = new List<ContentHitDto>();
      foreach (var hit in hits.Skip(start - 1).Take(max)) {
        var fits = budget.TryTake(hit);
        while (!fits && items.Count == 0 && hit.Lines.Count > 1) {           // the first one has to fit, or paging gets stuck
          hit.Lines.RemoveRange(hit.Lines.Count / 2, hit.Lines.Count - hit.Lines.Count / 2);
          fits = budget.TryTake(hit);
        }
        if (!fits) break;
        items.Add(hit);
      }

      var next = start + items.Count;
      var notes = new List<string>();
      if (items.Any(i => i.LineCount > i.Lines.Count))
        notes.Add("Where LineCount is higher than the lines shown, narrow the text or read the file with getItem.");
      if (tooBig > 0) notes.Add($"Not searched because they are over {MaxBytes / 1024 / 1024} MB: {tooBig}.");
      return new ContentHitsDto {
        Total = hits.Count,
        Next = items.Count > 0 && next <= hits.Count ? next : null,
        Note = notes.Count == 0 ? null : string.Join(" ", notes),
        Items = items
      };
    }
  }
}
