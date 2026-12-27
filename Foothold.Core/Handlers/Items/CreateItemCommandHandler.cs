using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace Foothold.Core.Handlers.Items {
  public record CreateItemCommand(
     int? ParentItemId,     
     int ItemTypeId,
     string ItemName,
     string? filePath,
     string? ItemContent,
     int? MachineId = null
   ) : IMcpRequest, IRequest<ItemDto?>;

  public class CreateItemCommandHandler(
    FootholdDb context,
    IItemCacheService sessionCache,
    ILogger<CreateItemCommandHandler> logger    
  ) : IRequestHandler<CreateItemCommand, ItemDto?> {
    private readonly FootholdDb _context = context;
    private readonly IItemCacheService _sessionCache = sessionCache;
    private readonly ILogger<CreateItemCommandHandler> _logger = logger;    
    public async Task<ItemDto?> Handle(CreateItemCommand request, CancellationToken cancellationToken) {

      if (request.ParentItemId.HasValue) {
        var parentExists = await _context.Items.AnyAsync(i => i.Id == request.ParentItemId && (!i.IsArchived), cancellationToken);
        if (!parentExists) {
          _logger.LogError("Parent item with id {ParentItemId} not found", request.ParentItemId);
          throw new Exception($"Parent item with id {request.ParentItemId} not found");
        }
      }

      var itemType = await _context.ItemTypes.FindAsync([request.ItemTypeId], cancellationToken);
      if (itemType == null) {
        _logger.LogError("ItemType with id {ItemTypeId} not found", request.ItemTypeId);
        throw new Exception($"ItemType with id {request.ItemTypeId} not found");
      }

      var nextRank = await _context.GetItemsNextRank(request.ParentItemId ?? 0, cancellationToken);      
      var contentHash = string.IsNullOrWhiteSpace(request.ItemContent) ? null : 
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.ItemContent)))[..16];
           
      var filePath = string.IsNullOrWhiteSpace(request.filePath) ? null : request.filePath.Trim();
      var fileExtension = string.IsNullOrWhiteSpace(filePath) ? null : Path.GetExtension(filePath);      

      var newRelatedItem = new Item {
        ParentId = request.ParentItemId,
        MachineId = request.MachineId,
        Rank = nextRank,
        Name = request.ItemName,
        ItemTypeId = itemType.Id,
        FilePath = filePath,
        Extension = fileExtension,
        Content = request.ItemContent,
        ContentHash = contentHash,
        Created = DateTime.UtcNow,        
      };

      using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
      try {
        _context.Items.Add(newRelatedItem);
        await _context.SaveChangesAsync(cancellationToken);

        await _context.SyncDefaultsByModelIdAsync(newRelatedItem.Id, newRelatedItem.ItemTypeId, cancellationToken);                 

        await transaction.CommitAsync(cancellationToken);
      } catch {
        await transaction.RollbackAsync(cancellationToken);
        _logger.LogError("Failed to create related item for parent item {ParentItemId}", request.ParentItemId);
        throw;
      }

      try {        
        var result = await _sessionCache.GetItemAsync(newRelatedItem.Id, cancellationToken, true);        
        return result;
      } catch (Exception ex) {
        _logger.LogError(ex, "Failed to retrieve newly created related item with id {ItemId}", newRelatedItem.Id);
        throw new Exception($"Failed to retrieve newly created related item with id {newRelatedItem.Id}");
      }

    }
  }
}
