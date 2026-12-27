using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;

namespace Foothold.Core.Entities {
  public class ItemType {
    public int Id { get; set; } = 0;
    public int? ParentTypeId { get; set; }
    public int Rank { get; set; } = 0;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Nav 
    public ItemType? ParentType { get; set; }
    public ICollection<ItemType> ChildTypes { get; set; } = new List<ItemType>();    
    public EditorType? Editor { get; set; }
    public ICollection<ItemPropertyDefault> PropertyDefaults { get; set; } = new List<ItemPropertyDefault>();
    public ICollection<Item> Items { get; set; } = new List<Item>();
  }


  public class ItemTypeConfiguration : IEntityTypeConfiguration<ItemType> {
    public void Configure(EntityTypeBuilder<ItemType> builder) {
      builder.ToTable("ItemTypes");
      builder.HasKey(x => x.Id);
      builder.Property(x => x.Id).ValueGeneratedOnAdd();
      builder.Property(x => x.Name).IsRequired().HasMaxLength(500);
      builder.Property(x => x.Description).HasMaxLength(-1);
      
      builder.HasOne(t => t.ParentType)
        .WithMany(t => t.ChildTypes)
        .HasForeignKey(t => t.ParentTypeId)
        .OnDelete(DeleteBehavior.Restrict)
        .IsRequired(false);

      builder.HasIndex(x => x.ParentTypeId);
      builder.HasIndex(x => new { x.ParentTypeId, x.Rank });
      builder.HasIndex(x => x.Name).IsUnique();


      // Seeding logic: Iterate through the Enum to create the entity data
      var seedData = Enum.GetValues(typeof(AItemType))
          .Cast<AItemType>()
          .Select(e => new ItemType {
            Id = (int)e,
            ParentTypeId = (int?)e.ParentType(),
            Rank = e.DefaultRank(),
            Name = e.ToString(),
            Description = e.Description(),            
          });

      builder.HasData(seedData);
    }
  }

}
