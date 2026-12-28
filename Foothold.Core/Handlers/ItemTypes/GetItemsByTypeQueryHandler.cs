using MediatR;
using Foothold.Core.Models;
using Foothold.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Foothold.Core.Extensions;

namespace Foothold.Core.Handlers.ItemTypes {

  /// <summary>
  /// Fills the property editors' lists, so it returns everything. Agents get SearchItemsQuery and
  /// GetItemTypesQuery instead, which are sized for a response.
  /// </summary>
  /// <param name="propertyItemId">For branches: only the ones under this repo.</param>
  public record GetItemsByItemTypeQuery(
    int ItemTypeId, 
    int? propertyItemId = null
  ) : IRequest<List<ItemLookup>>;  

  public class GetItemsByTypeQueryHandler : IRequestHandler<GetItemsByItemTypeQuery, List<ItemLookup>> {
    private const int BlurbLength = 200;     // a todo's content can be pages long

    private readonly FootholdDb _context;
    public GetItemsByTypeQueryHandler(FootholdDb context) {
      _context = context;
    }

    public async Task<List<ItemLookup>> Handle(GetItemsByItemTypeQuery request, CancellationToken cancellationToken) {
      var rt = (request.ItemTypeId == 0) ? AItemType.ActiveItemTypes : (AItemType)request.ItemTypeId;

      if (rt == AItemType.ActiveItemTypes) {
        return await _context.Items.Where(i => !i.IsArchived)
          .Join(_context.ItemTypes, i => i.ItemTypeId, it => it.Id,
            (i, it) => new ItemLookup(i.ItemTypeId, it.Name, it.Name))
          .Distinct()
          .ToListAsync(cancellationToken);
      }

      if (rt == AItemType.McpCommands) {
        return await _context.CommandDefs
          .OrderBy(c => c.Group).ThenBy(c => c.Code)
          .Select(c => new ItemLookup(c.Id, c.Code, c.Description))
          .ToListAsync(cancellationToken);
      }

      if (AItemTypeExtensions.GetLookupTypes().Contains(rt)) {  // regular lookup types are those that have child item types, so we return the child items as lookups
        return await _context.ItemTypes
          .Where(i => i.ParentTypeId == request.ItemTypeId).OrderBy(i => i.Name)
          .Select(i => new ItemLookup(i.Id, i.Description, i.Description))
          .ToListAsync(cancellationToken);
      }

      if (rt < AItemType.OrganizationModel) return [];

      if (rt == AItemType.GithubRepoBranchModel) {
        var repoId = request.propertyItemId;
        return await _context.Items
          .Where(i => i.ItemTypeId == request.ItemTypeId && !i.IsArchived && (repoId == null || i.ParentId == repoId))
          .OrderBy(i => i.Name)
          .Select(i => new ItemLookup(i.Id, i.Name, i.Name))
          .ToListAsync(cancellationToken);
      }

      var types = InPlaceOf(rt).Select(t => (int)t).ToList();
      return await _context.Items
        .Where(i => types.Contains(i.ItemTypeId) && !i.IsArchived)
        .OrderBy(i => i.Name)
        .Select(i => new ItemLookup(i.Id, i.Name, i.Content == null ? null : i.Content.Substring(0, BlurbLength)))
        .ToListAsync(cancellationToken);
    }

    /// <summary>The types that will do where a property asks for this one.</summary>
    private static AItemType[] InPlaceOf(AItemType type) => type switch {
      AItemType.DeskModel => [AItemType.DeskModel, AItemType.DeskLogModel],
      AItemType.PresenceAppUiGatewayModel or AItemType.PresenceLmStudioGatewayModel
        or AItemType.PresenceClaudeGatewayModel or AItemType.PresenceGrokGatewayModel => [
          AItemType.PresenceAppUiGatewayModel, AItemType.PresenceLmStudioGatewayModel,
          AItemType.PresenceClaudeGatewayModel, AItemType.PresenceGrokGatewayModel],
      AItemType.PresModelLmStudioModel or AItemType.PresModelClaudeModel or AItemType.PresModelGrokModel => [
          AItemType.PresModelHumanModel, AItemType.PresModelLmStudioModel,
          AItemType.PresModelClaudeModel, AItemType.PresModelGrokModel],
      _ => [type]
    };
  }
}
