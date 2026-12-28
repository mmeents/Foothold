using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.ItemTypes {

  /// <summary>
  /// Types, never items: SearchItemsQuery lists the items of a type. With 0, every group and every type an item in
  /// the tree can have. With an id, that type and the ones below it: a group's values, or what a tree type holds.
  /// Null when there is no such type.
  /// </summary>
  public record GetItemTypesQuery(int ItemTypeId = 0) : IMcpRequest, IRequest<List<ItemTypeRow>?>;

  /// <param name="ItemCount">How many items have this type. Null for groups and their values, which are not items.</param>
  public record ItemTypeRow(int Id, string Name, string? Description, int? ParentTypeId, int? ItemCount);

  public class GetItemTypesQueryHandler(FootholdDb context) : IRequestHandler<GetItemTypesQuery, List<ItemTypeRow>?> {
    private const int FirstTreeType = (int)AItemType.OrganizationModel;

    public async Task<List<ItemTypeRow>?> Handle(GetItemTypesQuery request, CancellationToken cancellationToken) {
      var id = request.ItemTypeId;
      var groups = AItemTypeExtensions.GetLookupTypes().Select(t => (int)t).ToList();

      var types = await context.ItemTypes.AsNoTracking()
        .Where(t => id == 0 ? t.Id >= FirstTreeType || groups.Contains(t.Id) : t.Id == id || t.ParentTypeId == id)
        .OrderBy(t => t.Id)
        .Select(t => new { t.Id, t.Name, t.Description, t.ParentTypeId })
        .ToListAsync(cancellationToken);
      if (types.Count == 0) return null;

      var counts = await context.Items.AsNoTracking().Where(i => !i.IsArchived)
        .GroupBy(i => i.ItemTypeId)
        .Select(g => new { TypeId = g.Key, Count = g.Count() })
        .ToDictionaryAsync(g => g.TypeId, g => g.Count, cancellationToken);

      var rows = types.OrderBy(t => t.Id == id ? 0 : 1).ThenBy(t => t.Id)
        .Select(t => new ItemTypeRow(t.Id, t.Name, t.Description, t.ParentTypeId,
          t.Id >= FirstTreeType ? counts.GetValueOrDefault(t.Id) : null)).ToList();

      // Commands have their own table, so they are not types below the group.
      if (id == (int)AItemType.McpCommands) {
        var commands = await context.CommandDefs.AsNoTracking().OrderBy(c => c.Group).ThenBy(c => c.McpCode)
          .Select(c => new { c.Id, c.McpCode, c.Description }).ToListAsync(cancellationToken);
        rows.AddRange(commands.Select(c => new ItemTypeRow(c.Id, c.McpCode, c.Description, id, null)));
      }
      return rows;
    }
  }
}
