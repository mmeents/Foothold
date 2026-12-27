using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Constants;

namespace Foothold.Core.Entities {
  public class Session {
    public int Id { get; set; }    
    public int HarnessAppId { get; set; }    
    public int SysProcessNum { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;

    public DateTime Created { get; set; } = DateTime.UtcNow;
    public Session() { }

  }

  public class SessionConfiguration : IEntityTypeConfiguration<Session> {
    public void Configure(EntityTypeBuilder<Session> builder) {
      builder.ToTable("Sessions");
      builder.HasKey(x => x.Id);
      builder.Property(x => x.Id).ValueGeneratedOnAdd();
      builder.Property(x => x.HarnessAppId).IsRequired();
      builder.Property(x => x.SysProcessNum).IsRequired();
      builder.Property(x => x.Provider).IsRequired().HasMaxLength(100);
      builder.Property(x => x.UserName).IsRequired().HasMaxLength(100);
      builder.Property(x => x.Created).IsRequired();
    }
  }


  public static class SessionExtensions {
    public static async Task<Session?> Find(this FootholdDb context, string machineName, string provider, string userName) {
      var utcWindowStart = DateTime.UtcNow.AddMinutes(-Cx.SessionWindowMins);
      return await context.Sessions
        .FirstOrDefaultAsync(s => s.MachineName == machineName 
          && s.Provider == provider && s.UserName == userName && s.Created >= utcWindowStart);
    }

    public static async Task<Session?> AddSession(this FootholdDb context, string machineName, string provider, string userName, int harnessAppId, int sysProcessNum) {
      var session = new Session {
        MachineName = machineName,
        Provider = provider,
        UserName = userName,
        HarnessAppId = harnessAppId,
        SysProcessNum = sysProcessNum,
        Created = DateTime.UtcNow
      };
      await context.Sessions.AddAsync(session);
      await context.SaveChangesAsync();
      return session;
    }
  }

}
