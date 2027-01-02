using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace Foothold.Core.Handlers.Items {

  /// <summary>The project folders of every machine.</summary>
  public record ListProjectsQuery() : IMcpRequest, IRequest<ItemHitsDto>;

  /// <summary>Items with this text in their name, closest match first. With a type, the text may be left out.</summary>
  /// <param name="ItemTypeId">Only this type, or 0 for all.</param>
  /// <param name="MaxResults">Up to 100. 0 means 20: MCPSharp sends 0 for a parameter the agent left out.</param>
  /// <param name="Start">First match to return, counted from 1.</param>
  /// <param name="ForApp">For a person in the app's Find tab: longer pages, since they don't have to fit in an MCP response.</param>
  public record SearchItemsQuery(string? Text, int ItemTypeId = 0, int MaxResults = 0, int Start = 1, bool ForApp = false)
    : IMcpRequest, IRequest<ItemHitsDto>;

  public class ListProjectsQueryHandler(FootholdDb context) : IRequestHandler<ListProjectsQuery, ItemHitsDto> {
    public async Task<ItemHitsDto> Handle(ListProjectsQuery request, CancellationToken cancellationToken) {
      var query = context.Items.AsNoTracking()
        .Where(i => !i.IsArchived && i.ItemTypeId == (int)AItemType.ProjectFolderModel);
      return await query.ToHits(query.OrderBy(i => i.Name).ThenBy(i => i.Id), 1, 100, cancellationToken);
    }
  }

  public class SearchItemsQueryHandler(FootholdDb context) : IRequestHandler<SearchItemsQuery, ItemHitsDto> {
    public async Task<ItemHitsDto> Handle(SearchItemsQuery request, CancellationToken cancellationToken) {
      var text = request.Text?.Trim() ?? "";
      if (text.Length == 0 && request.ItemTypeId == 0) throw new ArgumentException("Give a name to search for, a type, or both.");

      var all = context.Items.AsNoTracking().Where(i => !i.IsArchived);
      if (request.ItemTypeId != 0) all = all.Where(i => i.ItemTypeId == request.ItemTypeId);
      var start = Math.Max(request.Start, 1);
      var (usual, most, chars) = request.ForApp ? (200, 200, ItemHitExt.AppChars) : (20, 100, ItemHitExt.McpChars);
      var max = request.MaxResults <= 0 ? usual : Math.Min(request.MaxResults, most);
      if (text.Length == 0) return await all.ToHits(all.OrderBy(i => i.Name).ThenBy(i => i.Id), start, max, cancellationToken, chars);

      // The shortest name has the least extra text around the match.
      var query = all.Where(i => i.Name.Contains(text));
      var hits = await query.ToHits(query.OrderBy(i => i.Name.Length).ThenBy(i => i.Name).ThenBy(i => i.Id), start, max, cancellationToken, chars);
      var words = WordsOf(text);
      if (hits.Total > 0 || words.Count < 2) return hits;

      // Long names are easy to get slightly wrong, so ScanProjectHandler still finds ScanProjectFolderCommandHandler.
      var (hasEnough, score) = ByWords(words);
      query = all.Where(hasEnough);
      hits = await query.ToHits(query.OrderByDescending(score).ThenBy(i => i.Name.Length).ThenBy(i => i.Id), start, max, cancellationToken, chars);
      if (hits.Total > 0) hits.Note = $"No name contains '{text}'. These have most of its words, closest first.";
      return hits;
    }

    /// <summary>Splits on capitals, digits and anything that isn't a letter. IItemCache gives item and cache.</summary>
    private static List<string> WordsOf(string text) =>
      Regex.Matches(text, @"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\d+")
        .Select(m => m.Value.ToLowerInvariant()).Where(w => w.Length > 1).Distinct().Take(10).ToList();

    // Built by hand, because EF can't count over a list without OPENJSON, which compatibility level 120 lacks.
    private static (Expression<Func<Item, bool>> HasEnough, Expression<Func<Item, int>> Score) ByWords(List<string> words) {
      var item = Expression.Parameter(typeof(Item), "i");
      var name = Expression.Property(item, nameof(Item.Name));
      var contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
      var score = words
        .Select(w => (Expression)Expression.Condition(
          Expression.Call(name, contains, Expression.Constant(w)), Expression.Constant(1), Expression.Constant(0)))
        .Aggregate(Expression.Add);
      var enough = Expression.GreaterThanOrEqual(score, Expression.Constant((words.Count + 1) / 2));
      return (Expression.Lambda<Func<Item, bool>>(enough, item), Expression.Lambda<Func<Item, int>>(score, item));
    }
  }

  internal static class ItemHitExt {
    public const int McpChars = Cx.resultMcpMaxCharLength - 2000;     // room for the tool's envelope, as in ItemPageExt
    public const int AppChars = 200_000;                              // still a limit: the log keeps every answer

    private static readonly Expression<Func<Item, ItemHitDto>> ToHit = i => new ItemHitDto {
      Id = i.Id,
      ParentId = i.ParentId,
      Name = i.Name,
      TypeId = i.ItemTypeId,
      Type = i.ItemType.Name,
      MachineName = i.Machine == null ? null : i.Machine.Name,
      FilePath = i.FilePath,
      NodeCount = i.Children.Count(c => !c.IsArchived)
    };

    /// <summary>As many as fit in `chars`, one MCP response unless told otherwise, up to max.</summary>
    public static async Task<ItemHitsDto> ToHits(this IQueryable<Item> query, IOrderedQueryable<Item> ordered,
        int start, int max, CancellationToken cancellationToken, int chars = McpChars) {
      var total = await query.CountAsync(cancellationToken);
      var hits = await ordered.Skip(start - 1).Take(max).Select(ToHit).ToListAsync(cancellationToken);
      var budget = new PageBudget(chars);
      var items = hits.TakeWhile(h => budget.TryTake(h)).ToList();
      var next = start + items.Count;
      return new ItemHitsDto { Total = total, Items = items, Next = items.Count > 0 && next <= total ? next : null };
    }
  }
}
