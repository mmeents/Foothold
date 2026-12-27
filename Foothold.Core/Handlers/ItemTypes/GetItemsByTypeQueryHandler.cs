using MediatR;
using Foothold.Core.Models;
using Foothold.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Foothold.Core.Extensions;

namespace Foothold.Core.Handlers.ItemTypes {

  public record GetItemsByItemTypeQuery(
    int ItemTypeId, 
    int? propertyItemId = null
  ) : IRequest<List<ItemLookup>>;  

  public class GetItemsByTypeQueryHandler : IRequestHandler<GetItemsByItemTypeQuery, List<ItemLookup>> {
    private readonly FootholdDb _context;
    public GetItemsByTypeQueryHandler(FootholdDb context) {
      _context = context;
    }

    public async Task<List<ItemLookup>> Handle(GetItemsByItemTypeQuery request, CancellationToken cancellationToken) {
      var rt = (AItemType)request.ItemTypeId;
      var lookuptypes = AItemTypeExtensions.GetLookupTypes();
      if (rt == AItemType.ActiveItemTypes) {
        var activeTypes = await _context.Items.Where(i => !i.IsArchived)
       .Join(_context.ItemTypes, i => i.ItemTypeId, it => it.Id,
         (i, it) => new ItemLookup(i.ItemTypeId, it.Name, it.Name))
       .Distinct()
       .ToListAsync(cancellationToken);
        return activeTypes;
      } else if (rt == AItemType.McpCommands){ 
        var items = await _context.CommandDefs
          .OrderBy(c => c.Group).ThenBy(c => c.Code)
          .Select(c => new ItemLookup(c.Id, c.Code, c.Description))
          .ToListAsync(cancellationToken);
        return items;        
      } else if (lookuptypes.Contains(rt)) {  // regular lookup types are those that have child item types, so we return the child items as lookups
        var items = await _context.ItemTypes
          .Where(i => i.ParentTypeId == request.ItemTypeId).OrderBy(i => i.Name)
          .Select(i => new ItemLookup(i.Id, i.Description, i.Description))
          .ToListAsync(cancellationToken);
        return items;      
      } else { 
        if (rt >= AItemType.OrganizationModel) {

          if (rt == AItemType.GithubRepoBranchModel) {
            if (request.propertyItemId.HasValue) {
              var items = await _context.Items
                .Where(r => r.ParentId == request.propertyItemId.Value 
                  && r.ItemTypeId == (int)AItemType.GithubRepoBranchModel && !r.IsArchived)
                .Select(i => new ItemLookup(i.Id, i.Name, i.Name))
                .ToListAsync(cancellationToken);
              return items;
            } else {
              var items = await _context.Items
                .Where(i => i.ItemTypeId == (int)AItemType.GithubRepoBranchModel && !i.IsArchived)
                .Select(i => new ItemLookup(i.Id, i.Name, i.Name))
                .ToListAsync(cancellationToken);
              return items;
            }
          
          } else if (rt == AItemType.DeskModel) {
            var items = await _context.Items
              .Where(i => (i.ItemTypeId == (int)AItemType.DeskModel || i.ItemTypeId == (int)AItemType.DeskLogModel) && !i.IsArchived)
              .OrderBy(i => i.Name)
              .Select(i => new ItemLookup(i.Id, i.Name, i.Content))
              .ToListAsync(cancellationToken);
            return items;
          } else if (rt == AItemType.PresenceLmStudioGatewayModel || rt == AItemType.PresenceClaudeGatewayModel || rt == AItemType.PresenceAppUiGatewayModel || rt == AItemType.PresenceGrokGatewayModel) {
            var items = await _context.Items
              .Where(i => (i.ItemTypeId == (int)AItemType.PresenceLmStudioGatewayModel 
                || i.ItemTypeId == (int)AItemType.PresenceClaudeGatewayModel
                || i.ItemTypeId == (int)AItemType.PresenceGrokGatewayModel
                || i.ItemTypeId == (int)AItemType.PresenceAppUiGatewayModel) && !i.IsArchived)
              .OrderBy(i => i.Name)
              .Select(i => new ItemLookup(i.Id, i.Name, i.Content))
              .ToListAsync(cancellationToken);
            return items;

          } else if (rt == AItemType.PresModelLmStudioModel || rt == AItemType.PresModelClaudeModel || rt == AItemType.PresModelGrokModel) {

            var items = await _context.Items
              .Where(i => (i.ItemTypeId == (int)AItemType.PresModelLmStudioModel 
                || i.ItemTypeId == (int)AItemType.PresModelClaudeModel
                || i.ItemTypeId == (int)AItemType.PresModelGrokModel
                || i.ItemTypeId == (int)AItemType.PresModelHumanModel) && !i.IsArchived)
              .OrderBy(i => i.Name)
              .Select(i => new ItemLookup(i.Id, i.Name, i.Content))
              .ToListAsync(cancellationToken);
            return items;

          } else {
            var items = await _context.Items
              .Where(i => i.ItemTypeId == request.ItemTypeId && !i.IsArchived)
              .OrderBy(i => i.Name)
              .Select(i => new ItemLookup(i.Id, i.Name, i.Content))
              .ToListAsync(cancellationToken);
            return items;
          }
        }  
        
        else return new List<ItemLookup>();
      }
    }
  }
}
