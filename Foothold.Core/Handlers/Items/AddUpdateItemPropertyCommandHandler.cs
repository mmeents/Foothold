using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using MediatR;

namespace Foothold.Core.Handlers.Items {

  public record AddUpdateItemPropertyCommand(
    int Id,
    int ItemId,
    string PropertyName,
    string? PropertyValue = null,
    int? PropertyValueTypeId = null,
    int? PropertyEditorTypeId = null,
    int? ReferenceItemTypeId = null,
    int Rank = 1
  ) : IMcpRequest, IRequest<ItemPropertyDto>;

  public class AddUpdateItemPropertyCommandHandler :  IRequestHandler<AddUpdateItemPropertyCommand, ItemPropertyDto> {
    private readonly FootholdDb _context;    
    

    public AddUpdateItemPropertyCommandHandler(
      FootholdDb context) {
      _context = context;      
    }

    public async Task<ItemPropertyDto> Handle(AddUpdateItemPropertyCommand request, CancellationToken cancellationToken) {
      DateTime markUtc = DateTime.UtcNow;
      
      ItemProperty? property;
      int id = 0;

      if (request.Id == 0) {
        // Create new property
        property = new ItemProperty(          
          request.ItemId,
          request.PropertyName,
          request.PropertyValue,
          request.PropertyValueTypeId,
          request.ReferenceItemTypeId,
          request.PropertyEditorTypeId,
          request.Rank);

        await _context.ItemProperties.AddAsync(property, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

      } else {
        // Update existing property
        id = request.Id;
        property = await _context.ItemProperties.FindAsync(new object[] { request.Id }, cancellationToken);
        if (property == null) {
          throw new InvalidOperationException($"ModelProperty with id {request.Id} not found");
        }

        property.Update(request.PropertyValue, request.PropertyValueTypeId, request.ReferenceItemTypeId,  request.PropertyEditorTypeId);
        _context.ItemProperties.Update(property);
        await _context.SaveChangesAsync(cancellationToken);
      }

      property = await _context.ItemProperties.FindAsync(new object[] { property.Id }, cancellationToken);      
      var response = property?.ToDto() ?? throw new Exception("Property not found after update");            
      return response;
    }
  }

  public static class PropUpdateExt {

    public static async Task SetProperty(this IMediator mediator, ItemDto item, string propertyName, string propertyValue) {
      var prop = item.Properties.FirstOrDefault(p => p.Name == propertyName);
      if (prop != null) {
        prop.Value = propertyValue;
        prop.ValueHash = propertyValue.ComputeHash();
        await prop.SaveProp(item, mediator).ConfigureAwait(false);
      }
    }

    public static async Task SaveProp(this ItemPropertyDto property, ItemDto item, IMediator mediator) {
      var updatedProp = await mediator.Send(new AddUpdateItemPropertyCommand(
        property.Id,
        property.ItemId,
        property.Name,
        property.Value,
        property.ValueDataTypeId,
        property.EditorTypeId,
        property.ReferenceItemTypeId,
        property.Rank
      ));
      if (updatedProp != null) {
        if (item != null) {
          item.AddOrUpdateProperty(updatedProp);
        }
      }
    }

    public static async Task<ItemDto> UpdateItemProp(this IMediator mediator, ItemDto importItem, ItemPropertyDto itemProp) {
      if (itemProp == null) {
        throw new ArgumentNullException(nameof(itemProp));
      }
      var result = await mediator.Send( new AddUpdateItemPropertyCommand(
        itemProp.Id,
        itemProp.ItemId,
        itemProp.Name,
        itemProp.Value,
        itemProp.ValueDataTypeId,
        itemProp.EditorTypeId,
        itemProp.ReferenceItemTypeId,
        itemProp.Rank
      ));
      importItem.AddOrUpdateProperty(result);
      return importItem;
    }    

    private static void AddOrUpdateProperty(this ItemDto item, ItemPropertyDto property) {
      var existingProperty = item.Properties.FirstOrDefault(p => p.Name == property.Name);
      if (existingProperty != null) {
        existingProperty.Value = property.Value;
        existingProperty.ValueHash = property.Value.ComputeHash();
      } else {
        property.ValueHash = property.Value.ComputeHash();
        item.Properties.Add(property);
      }
    }

  }
}
