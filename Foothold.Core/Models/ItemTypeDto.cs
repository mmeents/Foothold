using System;
using System.Text.Json.Serialization;
using Foothold.Core.Entities;

namespace Foothold.Core.Models {
  public class ItemTypeDto {
    public int Id { get; set; } = 0;
    public int? ParentTypeId { get; set; }
    public int Rank { get; set; } = 0;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;    

    [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
    public ItemTypeDto? ParentType { get; set; }
    public ICollection<ItemTypeDto> ChildTypes { get; set; } = new List<ItemTypeDto>();

    public EditorTypeDto? EditorType { get; set; }

    public ItemTypeDto() { }
  }

  public static class ItemTypeDtoExtensions {
    public static ItemTypeDto ToDto(this ItemType itemType) {
      return new ItemTypeDto {
        Id = itemType.Id,
        ParentTypeId = itemType.ParentTypeId,
        Rank = itemType.Rank,
        Name = itemType.Name,
        Description = itemType.Description,        
        ParentType = itemType.ParentType?.ToDto(),
        EditorType = itemType.Editor != null ? new EditorTypeDto {
          Id = itemType.Editor.Id,
          Name = itemType.Editor.Name
        } : null
      };
    }
  }
}
