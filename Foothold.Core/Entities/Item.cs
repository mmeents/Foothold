using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Enums;

namespace Foothold.Core.Entities {
  public class Item {
    public int Id { get; set; } = 0;
    public int? ParentId { get; set; } = null;
    public int? MachineId { get; set; } = null;    
    public int Rank { get; set; } = 0;    
    
    public int ItemTypeId { get; set; } = (int)AItemType.NotSet;
    public bool IsFolder { get; set; } = false;
    public bool IsArchived { get; set; } = false;
    public bool IsBinary { get; set; } = false;
    public string Name { get; set; } = string.Empty;
    public string? FilePath { get; set; } = null;

    public int? RepositoryId { get; set; } = null;
    public string? GitPath { get; set; } = null;
    public string? GitBlobSha { get; set; } = null;

    public long? SizeInBytes { get; set; } = null;
    public string? Extension { get; set; } = null;
        
    public string? Content { get; set; } = null;
    public string? ContentHash { get; set; } = null;

    public DateTime? Created { get; set; } = null;
    public DateTime? Modified { get; set; } = null;
    public DateTime? Indexed { get; set; } = null;


    // Nav properties
    public ItemType ItemType { get; set; } = null!;    
    public ICollection<ItemProperty> Properties { get; set; } = new List<ItemProperty>();
    public Item? Parent { get; set; } = null;
    public Item? Repository { get; set; } = null;
    public Item? Machine { get; set; } = null;
    
    public ICollection<Item> Children { get; set; } = new List<Item>();    

    public Item() { }

  }

  public class ItemConfiguration : IEntityTypeConfiguration<Item> {
    public void Configure(EntityTypeBuilder<Item> builder) {
      builder.ToTable("Items");
      builder.HasKey(x => x.Id);

      builder.Property(x => x.Id).ValueGeneratedOnAdd();
      builder.Property(x => x.ParentId).IsRequired(false);
      builder.Property(x => x.MachineId).IsRequired(false);
      builder.Property(x => x.Rank).HasDefaultValue(0);
      builder.Property(x => x.ItemTypeId).IsRequired();
      builder.Property(x => x.IsFolder).IsRequired().HasDefaultValue(false);
      builder.Property(x => x.IsArchived).HasDefaultValue(false);

      builder.Property(x => x.Name).IsRequired().HasMaxLength(500); // Cx.NameFieldMaxLength);
      builder.Property(x => x.FilePath).IsRequired(false).HasMaxLength(1000);

      builder.Property(x => x.RepositoryId).IsRequired(false);
      builder.Property(x => x.GitPath).UseCollation("Latin1_General_100_BIN2").HasMaxLength(1000).IsRequired(false);
      builder.Property(x => x.GitBlobSha).HasMaxLength(64).IsRequired(false);

      builder.Property(x => x.SizeInBytes).IsRequired(false);
      builder.Property(x => x.Extension).HasMaxLength(20).IsRequired(false);

      builder.Property(x => x.Content).HasMaxLength(-1).IsRequired(false);
      builder.Property(x => x.ContentHash).HasMaxLength(64).IsRequired(false);

      builder.Property(x => x.Created).IsRequired(false).HasDefaultValueSql("GETUTCDATE()");      
      builder.Property(x => x.Modified).IsRequired(false);
      builder.Property(x => x.Indexed).IsRequired(false);
      builder.HasOne(x => x.Repository).WithMany().HasForeignKey(x => x.RepositoryId).OnDelete(DeleteBehavior.Restrict);
      builder.HasOne(x => x.ItemType).WithMany(x => x.Items).HasForeignKey(x => x.ItemTypeId).OnDelete(DeleteBehavior.Restrict);
      builder.HasMany(m => m.Properties).WithOne(p => p.Item).HasForeignKey(p => p.ItemId).OnDelete(DeleteBehavior.Cascade);

      builder.HasOne(f => f.Parent).WithMany(f => f.Children).HasForeignKey(f => f.ParentId).OnDelete(DeleteBehavior.Restrict); // Prevent cascade delete issues
      builder.HasOne(x => x.Machine).WithMany().HasForeignKey(x => x.MachineId).OnDelete(DeleteBehavior.Restrict);
      builder.HasIndex(x => new { x.MachineId, x.ItemTypeId });

    }
  }


}
