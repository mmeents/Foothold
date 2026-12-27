using Foothold.Core.Entities;
using Foothold.Core.Models;
using System.Linq.Expressions;

/// <summary> 
/// the item projection... Read it and weep, you all, lol.
/// </summary>  

namespace Foothold.Core.Extensions {
  public static class ItemProjections {   

  public static readonly Expression<Func<ItemProperty, ItemPropertyDto>> ToPropertyDto =
    p => new ItemPropertyDto {
      Id = p.Id,
      ItemId = p.ItemId,
      Name = p.Name,
      Value = p.Value,
      ValueHash = p.ValueHash,
      ValueDataTypeId = p.ValueDataTypeId,
      ReferenceItemTypeId = p.ReferenceItemTypeId,
      EditorTypeId = p.EditorTypeId, 
      Rank = p.Rank,
      ValueType = p.ValueType == null
        ? new DataTypeDto { Id = (int)ADataType.None, Name = "None" }
        : new DataTypeDto { Id = p.ValueType.Id, Name = p.ValueType.Name },
      Editor = p.Editor == null
        ? new EditorTypeDto { Id = (int)AEditorType.None, Name = "None" }
        : new EditorTypeDto {
          Id = p.Editor.Id,
          Name = p.Editor.Name,          
          Rank = p.Editor.Rank
        },
      ReferenceItemType = p.ReferenceItemType == null
        ? null
        : new ItemTypeDto { Id = p.ReferenceItemType.Id, Name = p.ReferenceItemType.Name }
    };

  public static readonly Expression<Func<Item, ItemDto>> ToItemDto =
    i => new ItemDto {
      Id = i.Id,
      ParentId = i.ParentId,
      MachineId = i.MachineId,
      Rank = i.Rank,
      ItemTypeId = i.ItemTypeId,
      IsFolder = i.IsFolder,
      IsArchived = i.IsArchived,
      IsBinary = i.IsBinary,     
      Name = i.Name,
      FilePath = i.FilePath,
      RepositoryId = i.RepositoryId,
      GitPath = i.GitPath,
      GitBlobSha = i.GitBlobSha,
      SizeInBytes = i.SizeInBytes,
      Extension = i.Extension,
      Content = i.Content,    
      ContentHash = i.ContentHash,
      Created = i.Created,
      Modified = i.Modified,
      Indexed = i.Indexed,
      ItemType = new ItemTypeDto {
        Id = i.ItemType.Id,
        Name = i.ItemType.Name,        
        Rank = i.ItemType.Rank
      },
      Machine = i.Machine == null ? null : new ItemDto {
        Id = i.Machine.Id,
        ParentId = i.Machine.ParentId,
        MachineId = i.Machine.MachineId,
        Rank = i.Machine.Rank,
        ItemTypeId = i.Machine.ItemTypeId,
        IsFolder = i.Machine.IsFolder,
        IsArchived = i.Machine.IsArchived,
        IsBinary = i.Machine.IsBinary,
        Name = i.Machine.Name,
        FilePath = i.Machine.FilePath,
        RepositoryId = i.Machine.RepositoryId,
        GitPath = i.Machine.GitPath,
        GitBlobSha = i.Machine.GitBlobSha,
        SizeInBytes = i.Machine.SizeInBytes,
        Extension = i.Machine.Extension,
        Content = i.Machine.Content,
        ContentHash = i.Machine.ContentHash,
        Created = i.Machine.Created,
        Modified = i.Machine.Modified,
        Indexed = i.Machine.Indexed
      },
      Properties = i.Properties.AsQueryable().OrderBy(p => p.Rank).Select(ToPropertyDto).ToList(),
      Parent = i.Parent == null ? null : new ItemDto {
        Id = i.Parent.Id,
        ParentId = i.Parent.ParentId,
        MachineId = i.Parent.MachineId,
        Rank = i.Parent.Rank,
        ItemTypeId = i.Parent.ItemTypeId,
        IsFolder = i.Parent.IsFolder,
        IsArchived = i.Parent.IsArchived,
        IsBinary = i.Parent.IsBinary,
        Name = i.Parent.Name,
        FilePath = i.Parent.FilePath,
        RepositoryId = i.Parent.RepositoryId,
        GitPath = i.Parent.GitPath,
        GitBlobSha = i.Parent.GitBlobSha,
        SizeInBytes = i.Parent.SizeInBytes,
        Extension = i.Parent.Extension,
        Content = i.Parent.Content,
        ContentHash = i.Parent.ContentHash,
        Created = i.Parent.Created,
        Modified = i.Parent.Modified,
        Indexed = i.Parent.Indexed
      },
      Repository = i.Repository == null ? null : new ItemDto {
        Id = i.Repository.Id,
        ParentId = i.Repository.ParentId,
        MachineId = i.Repository.MachineId,
        Rank = i.Repository.Rank,
        ItemTypeId = i.Repository.ItemTypeId,
        IsFolder = i.Repository.IsFolder,
        IsArchived = i.Repository.IsArchived,
        IsBinary = i.Repository.IsBinary,
        Name = i.Repository.Name,
        FilePath = i.Repository.FilePath,
        RepositoryId = i.Repository.RepositoryId,
        GitPath = i.Repository.GitPath,
        GitBlobSha = i.Repository.GitBlobSha,
        SizeInBytes = i.Repository.SizeInBytes,
        Extension = i.Repository.Extension,
        Content = i.Repository.Content,
        ContentHash = i.Repository.ContentHash,
        Created = i.Repository.Created,
        Modified = i.Repository.Modified,
        Indexed = i.Repository.Indexed
      },
      Children = i.Children.AsQueryable().OrderBy(c => c.Rank).Select(c => new ItemDto {
        Id = c.Id,
        ParentId = c.ParentId,
        MachineId = c.MachineId,
        Rank = c.Rank,
        ItemTypeId = c.ItemTypeId,
        IsFolder = c.IsFolder,
        IsArchived = c.IsArchived,
        IsBinary = c.IsBinary,
        Name = c.Name,
        FilePath = c.FilePath,
        RepositoryId = c.RepositoryId,
        GitPath = c.GitPath,
        GitBlobSha = c.GitBlobSha,
        SizeInBytes = c.SizeInBytes,
        Extension = c.Extension,
        Content = c.Content,
        ContentHash = c.ContentHash,
        Created = c.Created,
        Modified = c.Modified,
        Indexed = c.Indexed
      }).ToList()
    }; 

  }
}
