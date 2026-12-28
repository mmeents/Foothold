using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Foothold.Core.Entities {
  public class ChangeLog {
    public long Id { get; set; }              // the app polls on this; SignalR sends it later
    public int ItemId { get; set; }
    public int SessionId { get; set; }        // who; the todo attempt can join it later
    public int CommandId { get; set; }        // ACmd
    public string Field { get; set; } = "";   // Content, Name, or a property's name
    public byte[]? Before { get; set; }       // the whole text, gzipped
    public byte[]? After { get; set; }
    public string? BeforeHash { get; set; }
    public string? AfterHash { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? ReviewedUtc { get; set; }
  }

  public class ChangeLogConfiguration : IEntityTypeConfiguration<ChangeLog> {
    public void Configure(EntityTypeBuilder<ChangeLog> builder) {
      builder.ToTable("ChangeLogs");
      builder.HasKey(x => x.Id);

      builder.Property(x => x.Id).ValueGeneratedOnAdd();
      builder.Property(x => x.ItemId).IsRequired();
      builder.Property(x => x.SessionId).IsRequired();
      builder.Property(x => x.CommandId).IsRequired();
      builder.Property(x => x.Field).IsRequired().HasMaxLength(100);

      builder.Property(x => x.Before).HasColumnType("varbinary(max)").IsRequired(false);
      builder.Property(x => x.After).HasColumnType("varbinary(max)").IsRequired(false);
      builder.Property(x => x.BeforeHash).HasMaxLength(64).IsRequired(false);
      builder.Property(x => x.AfterHash).HasMaxLength(64).IsRequired(false);

      builder.Property(x => x.CreatedUtc).IsRequired().HasDefaultValueSql("GETUTCDATE()");
      builder.Property(x => x.ReviewedUtc).IsRequired(false);

      builder.HasIndex(x => new { x.ItemId, x.Id });
      builder.HasIndex(x => new { x.SessionId, x.Id });
      builder.HasIndex(x => x.CreatedUtc).HasFilter("[ReviewedUtc] IS NULL");
    }
  }


}
