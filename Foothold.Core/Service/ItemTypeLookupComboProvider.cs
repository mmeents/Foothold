using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.ItemTypes;
using Foothold.Core.Handlers.Templates;
using Foothold.Core.Interfaces;
using Foothold.Core.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Foothold.Core.Service {
  public interface IItemTypeLookupComboProvider : IComboBoxDataProvider { }

  /// <summary>
  /// Uses Mediator because types are complex and its a big if tree and done. Same with templates.
  /// </summary>
  public class ItemTypeLookupComboProvider : IItemTypeLookupComboProvider {
    private readonly IServiceScopeFactory _scopeFactory;
    public ItemTypeLookupComboProvider(IServiceScopeFactory scopeFactory) {
      _scopeFactory = scopeFactory;
    }

    public string GetDisplayText(object? value) {
      if (value == null) { return ""; }
      if (value is string strValue) {
        if (int.TryParse(strValue, out int itemTypeId)) {
          try {
            var iType = ((AItemType)itemTypeId).Description();
            if (iType != null) {
              return iType;
            }
          } catch (Exception) { }  // didnt' work, probably a reference to an item. 

          try {            
            using var scope = _scopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var aLookup = CoreExts.GetItemById(itemTypeId).GetAwaiter().GetResult();
            return aLookup?.Name ?? $"lookup for id: {itemTypeId} not found.";
          } catch (Exception) { }  // didnt' work, probably a reference to an item.          
        }
      }
      return $"unknown key {value}";
    }

    private List<ItemLookup>? _typesCache;

    /// <summary>The types an item in the tree can have.</summary>
    public async Task<IEnumerable<ItemLookup>> GetTypesAsync() {
      if (_typesCache != null) return _typesCache;
      using var scope = _scopeFactory.CreateScope();
      var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
      return await mediator.Send(new GetItemsByItemTypeQuery((int)AItemType.ActiveItemTypes));
    }

    /// <summary>For a group such as TodoStatuses, the types in it. For any other type, the items of that type.</summary>
    public async Task<IEnumerable<ItemLookup>> GetValuesAsync(int? itemTypeId, int? propertyItemId = null) {
      if (itemTypeId is null or 0) return Enumerable.Empty<ItemLookup>();
      using var scope = _scopeFactory.CreateScope();
      var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
      return await mediator.Send(new GetItemsByItemTypeQuery(itemTypeId.Value, propertyItemId));
    }

    public async Task<ItemDto?> GetItemByIdAsync(int id) {
      using var scope = _scopeFactory.CreateScope();
      var footholdDb = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var result = await footholdDb.GetItemDtoById(id);
      return result;
    }

    public async Task<string> RenderTemplate(ItemPropertyDto field, CancellationToken cancellationToken) {
      if (field == null || field.Value == null) return "";
      try {
        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new RenderFieldTemplate(field), cancellationToken);
        return result;
      } catch (Exception) {
        return $"error rendering template for key {field.Value}";
      }
    }
    
  }
}
