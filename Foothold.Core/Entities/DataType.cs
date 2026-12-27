using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;

namespace Foothold.Core.Entities {
  public class DataType {
    public int Id { get; set; } = 0;    
    public string Name { get; set; } = string.Empty;    
  }


  public class DataTypeConfiguration : IEntityTypeConfiguration<DataType> {
    public void Configure(EntityTypeBuilder<DataType> builder) {
      builder.ToTable("DataTypes");
      builder.HasKey(x => x.Id);
      builder.Property(x => x.Id).ValueGeneratedOnAdd();
      builder.Property(x => x.Name).IsRequired().HasMaxLength(500);      
      builder.HasIndex(x => x.Name).IsUnique();

      // Seeding logic: Iterate through the Enum to create the entity data
      var seedData = Enum.GetValues(typeof(ADataType))
          .Cast<ADataType>()
          .Select(e => new DataType {
            Id = (int)e,
            Name = e.ToString(),
          });

      builder.HasData(seedData);
    }
  }

  public enum ADataType {
    None = -1,
    Reference = 1,
    String = 2,
    Boolean = 3,
    Char = 4,

    Int = 5,
    Long = 6,
    Short = 7,

    Decimal = 8,
    Double = 9,          // Universal name for 'double'    
    Float = 10,          // Universal name for 'float'

    Byte = 11,

    DateTime = 12,
    Date = 13,
    Time = 14,
    DateTimeOffset = 15,

    Binary = 16,
    Guid = 17,
  }
}
