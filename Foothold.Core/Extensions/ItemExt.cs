using Foothold.Core.Entities;
using Foothold.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {
  public static class ItemExt {
    public static async Task<int> GetItemsNextRank(this FootholdDb context, int? itemId, CancellationToken cancellationToken = default) {
      var maxRank = await context.Items.Where(ir => ir.ParentId == itemId).MaxAsync(ir => (int?)ir.Rank, cancellationToken);
      return (maxRank ?? 0) + 1;
    }


    public static async Task<bool> SyncDefaultsByModelIdAsync(this FootholdDb context, int itemlId, int itemTypeId, CancellationToken cancellationToken = default) {

      var properties = await context.ItemProperties.Where(p => p.ItemId == itemlId).ToListAsync(cancellationToken);
      var expected = await context.ItemPropertyDefaults.Where(d => d.ItemTypeId == itemTypeId).ToListAsync(cancellationToken);

      bool updated = false;
      foreach (var property in expected) {
        var existing = properties.FirstOrDefault(p => p.Name == property.Key);

        if (existing == null) {
          existing = new ItemProperty {
            ItemPropertyDefaultId = property.Id,
            ItemId = itemlId,
            Name = property.Key,
            Value = property.DefaultValue,
            ValueHash = property.DefaultValue != null ? property.DefaultValue.ComputeHash() : null,
            ValueDataTypeId = property.ValueDataTypeId,
            ReferenceItemTypeId = property.ReferenceItemTypeId,
            EditorTypeId = property.EditorTypeId,   
            Rank = property.Rank
          };
          context.ItemProperties.Add(existing);
          updated = true;
        }
      }
      if (updated) {
        await context.SaveChangesAsync(cancellationToken);
      }
      return updated;
    }

    public static async Task<ItemDto?> GetItemDtoById(this FootholdDb context, int Id, CancellationToken cancellationToken = default) {
      var result = await context.Items
        .AsNoTracking()
        .Where(i => i.Id == Id && (!i.IsArchived))
        .Select(ItemProjections.ToItemDto)
        .AsSplitQuery()
        .FirstOrDefaultAsync(cancellationToken);
      return result;
    }

    public static ItemDto? Clone(this ItemDto? item) {
      if (item == null) return null;
      var props = item.Properties?.Select(p => new ItemPropertyDto {
        Id = p.Id,        
        ItemId = p.ItemId,
        Name = p.Name,
        Value = p.Value,
        ValueDataTypeId = p.ValueDataTypeId,
        ReferenceItemTypeId = p.ReferenceItemTypeId,
        EditorTypeId = p.EditorTypeId,
        Rank = p.Rank
      }).ToList();
      if (props == null) props = new List<ItemPropertyDto>();

      return new ItemDto {
        Id = item.Id,
        ParentId = item.ParentId,
        MachineId = item.MachineId,
        Rank = item.Rank,
        ItemTypeId = item.ItemTypeId,
        ItemTypeName = item.ItemTypeName,
        IsFolder = item.IsFolder,
        IsArchived = item.IsArchived,
        IsBinary = item.IsBinary,
        Name = item.Name,
        FilePath = item.FilePath,

        RepositoryId = item.RepositoryId,
        GitPath = item.GitPath,
        GitBlobSha = item.GitBlobSha,
        SizeInBytes = item.SizeInBytes,
        Extension = item.Extension,

        Content = item.Content,
        ContentHash = item.ContentHash,
        Created = item.Created,
        Modified = item.Modified,
        Indexed = item.Indexed,
        Parent = item.Parent,
        Machine = item.Machine,
        ItemType = item.ItemType,
        Properties = props
      };
    }

  }
}
