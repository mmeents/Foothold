using Foothold.Core.Entities;
using Foothold.Core.Models;

namespace Foothold.Core.Models {
  public class ItemDto {
    public int Id { get; set; }
    public int? ParentId { get; set; } = null;
    public int? MachineId { get; set; } = null;
    public int Rank { get; set; }
    public int ItemTypeId { get; set; }
    public string ItemTypeName { get; set; } = string.Empty;
    public bool IsFolder { get; set; }
    public bool IsArchived { get; set; }
    public bool IsBinary { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? FilePath { get; set; } = null;

    public int? RepositoryId { get; set; } = null;
    public string? GitPath { get; set; } = null;
    public string? GitBlobSha { get; set; } = null;

    public long? SizeInBytes { get; set; } = null;
    public string? Extension { get; set; } = null;

    public string? Content { get; set; } = string.Empty;
    public string? ContentHash { get; set; } = null;
    public DateTime? Created { get; set; }
    public DateTime? Modified { get; set; } = null;
    public DateTime? Indexed { get; set; } = null;


    public ItemDto? Parent { get; set; } = null;
    public ItemDto? Machine { get; set; } = null;
    public ItemDto? Repository { get; set; } = null;
    public ItemTypeDto ItemType { get; set; } = null!;
    public ICollection<ItemPropertyDto> Properties { get; set; } = [];    
    public ICollection<ItemDto> Children { get; set; } = [];
    

  }


  public static class ItemDtoExtensions {
    public static ItemDto ToDto(this Item item, bool includeRelations = false) {
      var dto = new ItemDto {
        Id = item.Id,
        ParentId = item.ParentId,
        MachineId = item.MachineId,
        Rank = item.Rank,
        ItemTypeId = item.ItemTypeId,
        ItemTypeName = item.ItemType?.Name ?? string.Empty,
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
        Created = item.Created ?? DateTime.MinValue,
        Modified = item.Modified,
        Indexed = item.Indexed,        
        ItemType = item.ItemType?.ToDto() ?? null!,
      };

      if (includeRelations) {
        dto.Parent = item.Parent?.ToDto();
        dto.Machine = item.Machine?.ToDto();
        dto.Children = item.Children?.Select(c => c.ToDto()).ToList() ?? [];
        dto.Properties = item.Properties?.Select(p => p.ToDto()).ToList() ?? [];
      }
      
      return dto;
    }
  }
}
