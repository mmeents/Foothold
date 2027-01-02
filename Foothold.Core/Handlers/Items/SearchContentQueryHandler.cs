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
  /// counts. The notes of items in the database are searched too: all of them, or those at and below InItemId.
  /// </summary>
  /// <param name="InItemId">A project folder, a folder, a file or any other item. 0 for everything on this machine.</param>
  /// <param name="NameContains">Only items with this in their name, such as .cs</param>
  /// <param name="MaxResults">Items, not lines. Up to 100. 0 means 20: MCPSharp sends 0 for what the agent left out.</param>
  /// <param name="Start">First matching item to return, counted from 1.</param>
  /// <param name="ForApp">For a person in the app's Find tab: the same hits in the same order, but longer pages.</param>
  public record SearchContentQuery(string? Text, int InItemId = 0, string? NameContains = null, bool MatchCase = false,
    int MaxResults = 0, int Start = 1, bool ForApp = false) : IMcpRequest, IRequest<ContentHitsDto>;

  public class SearchContentQueryHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<SearchContentQuery, ContentHitsDto> {

    private const int MaxBytes = 2 * 1024 * 1024; // bigger than any source file: data, or something generated

    /// <param name="LinesPerItem">How many lines of each item to list.</param>
    /// <param name="LinesInOneItem">The same when the search is in just that item.</param>
    private sealed record Limits(int Items, int MaxItems, int LinesPerItem, int LinesInOneItem, int Chars);
    private static readonly Limits ForMcp = new(20, 100, 10, 50, ItemHitExt.McpChars);
    private static readonly Limits ForApp = new(100, 100, 50, 500, ItemHitExt.AppChars);
    private const int LineLength = 200;
    private const int BeforeMatch = 60;

    private sealed record Candidate(int Id, string Name, string FilePath, long? SizeInBytes);

    private sealed class Note {
      public int Id { get; set; }
      public string Name { get; set; } = "";
      public string? Content { get; set; }
      public int? ParentId { get; set; }
      public string? ParentName { get; set; }
    }

    public async Task<ContentHitsDto> Handle(SearchContentQuery request, CancellationToken cancellationToken) {
      var text = request.Text ?? "";
      if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("text is empty.");
      if (text.Contains('\n') || text.Contains('\r')) throw new ArgumentException("Search for part of one line. text has a line break in it.");
      var comparison = request.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
      var name = request.NameContains?.Trim() ?? "";

      var (files, isOneFile) = await FindFiles(request.InItemId, name, cancellationToken);
      var limits = request.ForApp ? ForApp : ForMcp;
      var maxLines = isOneFile ? limits.LinesInOneItem : limits.LinesPerItem;
      var (hits, tooBig) = await ReadFiles(files, text, comparison, maxLines, cancellationToken);
      var notes = request.InItemId == 0 ? await FindNotes(text, name, cancellationToken) : await FindNotesIn(request.InItemId, text, name, cancellationToken);
      foreach (var note in notes) {
        if (Find(note.Content ?? "", text, comparison, note.Id == request.InItemId ? limits.LinesInOneItem : limits.LinesPerItem) is not { } hit) continue;   // SQL Server ignores case
        hit.Id = note.Id;
        hit.Name = note.Name;
        hit.Parent = note.ParentId == null ? null : $"{note.ParentId} {note.ParentName}";
        hits.Add(hit);
      }

      var max = request.MaxResults <= 0 ? limits.Items : Math.Min(request.MaxResults, limits.MaxItems);
      return ToPage(hits, tooBig, Math.Max(request.Start, 1), max, limits);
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
        if (scope.ItemTypeId is (int)AItemType.OrganizationModel or (int)AItemType.MachineModel)
          throw new InvalidOperationException($"Item {inItemId} is a {scope.Type}. Search in something below it, or leave inItemId out.");
        if (!isOneFile && scope.ItemTypeId is not ((int)AItemType.ProjectFolderModel or (int)AItemType.RelativeFolderModel)) return ([], false);   // no files below it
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

    private async Task<List<Note>> FindNotes(string text, string name, CancellationToken cancellationToken) {
      var query = context.Items.AsNoTracking()
        .Where(i => !i.IsArchived && i.ItemTypeId != (int)AItemType.RelativeFileModel
          && i.Content != null && i.Content.Contains(text));
      if (name.Length > 0) query = query.Where(i => i.Name.Contains(name));
      return await query.OrderBy(i => i.Id)
        .Select(i => new Note { Id = i.Id, Name = i.Name, Content = i.Content, ParentId = i.ParentId, ParentName = i.Parent == null ? null : i.Parent.Name })
        .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The same for an item and all that is below it. What a test run printed is left out, unless the search starts at
    /// the tests: it repeats the code, so a search in the project would mostly find old runs.
    /// </summary>
    private async Task<List<Note>> FindNotesIn(int itemId, string text, string name, CancellationToken cancellationToken) {
      const int file = (int)AItemType.RelativeFileModel, suite = (int)AItemType.TestSuiteModel, result = (int)AItemType.TestResultModel;
      var type = await context.Items.Where(i => i.Id == itemId).Select(i => i.ItemTypeId).FirstOrDefaultAsync(cancellationToken);
      var leftOut = type is suite or result ? 0 : result;
      return await context.Database.SqlQuery<Note>($"""
        WITH Below AS (
          SELECT Id FROM Items WHERE Id = {itemId}
          UNION ALL
          SELECT i.Id FROM Items i JOIN Below b ON i.ParentId = b.Id WHERE i.IsArchived = 0
        )
        SELECT i.Id, i.Name, i.Content, i.ParentId, p.Name AS ParentName
        FROM Below b JOIN Items i ON i.Id = b.Id LEFT JOIN Items p ON p.Id = i.ParentId
        WHERE i.ItemTypeId <> {file} AND i.ItemTypeId <> {leftOut}
          AND CHARINDEX({text}, i.Content) > 0 AND ({name} = '' OR CHARINDEX({name}, i.Name) > 0)
        ORDER BY i.ParentId, i.Rank, i.Id
        """).ToListAsync(cancellationToken);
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

    private static ContentHitsDto ToPage(List<ContentHitDto> hits, int tooBig, int start, int max, Limits limits) {
      var budget = new PageBudget(limits.Chars);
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
        notes.Add(limits == ForApp ? "Some have more lines with it than are listed."
          : "Where LineCount is higher than the lines shown, narrow the text or read the file with getItem.");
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
