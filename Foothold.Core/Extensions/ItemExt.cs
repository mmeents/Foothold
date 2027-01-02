using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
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

    /// <summary>
    /// Adds a database item with its type's default properties. Unlike CreateItemCommand it works inside the caller's
    /// transaction, and gives back the row itself, for more changes.
    /// </summary>
    internal static async Task<Item> AddItemRow(this FootholdDb context, int parentId, int? machineId, AItemType type, string name,
        CancellationToken cancellationToken) {

      var item = new Item {
        ParentId = parentId,
        MachineId = machineId,
        ItemTypeId = (int)type,
        Name = name.Length > Cx.NameFieldMaxLength ? name[..Cx.NameFieldMaxLength] : name,
        Rank = await context.GetItemsNextRank(parentId, cancellationToken),
        Created = DateTime.UtcNow
      };
      context.Items.Add(item);
      await context.SaveChangesAsync(cancellationToken);
      await context.SyncDefaultsByModelIdAsync(item.Id, item.ItemTypeId, cancellationToken);
      return item;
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

    /// <summary>The item and all that it is under, from the top down: "1 Org > 2 Machine > 17 Foothold". Empty when there is none.</summary>
    public static async Task<string> GetItemPath(this FootholdDb context, int itemId, CancellationToken cancellationToken = default) {
      var names = new List<string>();
      for (int? id = itemId; id != null && names.Count < 100;) {          // ends even if an item were below itself
        var item = await context.Items.AsNoTracking()
          .Where(i => i.Id == id)
          .Select(i => new { i.Id, i.Name, i.ParentId })
          .FirstOrDefaultAsync(cancellationToken);
        if (item == null) break;
        names.Insert(0, $"{item.Id} {item.Name}");
        id = item.ParentId;
      }
      return string.Join(" > ", names);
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
