using Microsoft.EntityFrameworkCore;  
using Foothold.Core.Entities; 

namespace Foothold.Core {
  public class FootholdDb : DbContext {
    protected FootholdDb(DbContextOptions options) : base(options) { }
    public FootholdDb(DbContextOptions<FootholdDb> options) : base(options) { }
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<ChangeLog> ChangeLogs => Set<ChangeLog>();
    public DbSet<CommandDef> CommandDefs => Set<CommandDef>();
    public DbSet<DataType> DataTypes => Set<DataType>();
    public DbSet<EditorType> EditorTypes => Set<EditorType>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ItemProperty> ItemProperties => Set<ItemProperty>();
    public DbSet<ItemPropertyDefault> ItemPropertyDefaults => Set<ItemPropertyDefault>();
    public DbSet<ItemType> ItemTypes => Set<ItemType>();

    public DbSet<MediatorLog> MediatorLogs => Set<MediatorLog>();
    public DbSet<Session> Sessions => Set<Session>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) {
      base.OnModelCreating(modelBuilder);
      modelBuilder.ApplyConfigurationsFromAssembly(typeof(FootholdDb).Assembly);
      }
    protected override void OnConfiguring(DbContextOptionsBuilder options) {
      options.UseSqlServer(o => o.UseCompatibilityLevel(120));
    }    
  }

}
