using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Enums;

namespace Foothold.Core.Entities {
  public class EditorType {
    public int Id { get; set; } = 0;
    public int Rank { get; set; } = 0;
    public string Name { get; set; } = string.Empty;
  }


  public class EditorTypeConfiguration : IEntityTypeConfiguration<EditorType> {
    public void Configure(EntityTypeBuilder<EditorType> builder) {
      builder.ToTable("EditorTypes");
      builder.HasKey(x => x.Id);
      builder.Property(x => x.Id).ValueGeneratedOnAdd();
      builder.Property(x => x.Rank).HasDefaultValue(0);      
      builder.Property(x => x.Name).IsRequired().HasMaxLength(500);
      builder.HasIndex(x => x.Name).IsUnique();            

      builder.HasData(
        new EditorType { Id = (int)AEditorType.None, Name = "None" },
        new EditorType { Id = (int)AEditorType.Hidden, Name = "Hidden" },
        new EditorType { Id = (int)AEditorType.Boolean, Name = "Boolean" },
        new EditorType { Id = (int)AEditorType.Integer, Name = "Integer" },
        new EditorType { Id = (int)AEditorType.String, Name = "String" },
        new EditorType { Id = (int)AEditorType.FileName, Name = "FileName" },
        new EditorType { Id = (int)AEditorType.Date, Name = "Date" },
        new EditorType { Id = (int)AEditorType.Time, Name = "Time" },
        new EditorType { Id = (int)AEditorType.Decimal, Name = "Decimal" },
        new EditorType { Id = (int)AEditorType.Password, Name = "Password" },
        new EditorType { Id = (int)AEditorType.LookupType, Name = "Lookup Type" },
        new EditorType { Id = (int)AEditorType.LookupItem, Name = "Lookup Item" },
        new EditorType { Id = (int)AEditorType.Memo, Name = "Memo" },
        new EditorType { Id = (int)AEditorType.Folder, Name = "Folder" },
        new EditorType { Id = (int)AEditorType.RelativeFolder, Name = "Relative Folder" },
        new EditorType { Id = (int)AEditorType.Url, Name = "URL" },
        new EditorType { Id = (int)AEditorType.Reference, Name = "Reference" },
        new EditorType { Id = (int)AEditorType.Template, Name = "Template" },
        new EditorType { Id = (int)AEditorType.CmdPicker, Name = "Command Picker" }
      );
    }
  }


  public enum AEditorType {
    None = -1,
    Hidden = 1,
    Boolean = 2,
    Integer = 3,
    String = 4,
    FileName = 5,
    Date = 6,
    Time = 7,
    Decimal = 8,
    Password = 9,
    LookupType = 10,
    LookupItem = 11,
    Memo = 12,
    Folder = 13,
    RelativeFolder = 14,
    Url = 15,
    Reference = 16,
    Template = 17,
    CmdPicker = 18,
  }

}
