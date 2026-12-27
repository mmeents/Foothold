using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Constants;
using Foothold.Core.Extensions;

namespace Foothold.Core.Entities {

  // Represents a mcp command definition in the system. used with DeskRoles to name the commands
  // that should be presented to the agent for the desk.
  // Version 154 is last version they were in the WeItemType enum, so we keep the legacy id for
  // reference and upgrade purposes.  Upgrade on the fly as used. (RoleCmds upgrades as needed.)
  public class CommandDef {
    public int Id { get; set; } = 0;    
    public string Code { get; set; } = string.Empty;
    public string McpCode { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

  }

  public class CommandDefConfiguration : IEntityTypeConfiguration<CommandDef> {
    public void Configure(EntityTypeBuilder<CommandDef> builder) {
      builder.ToTable("CommandDefs");
      builder.HasKey(c => c.Id);      
      builder.Property(c => c.Code).IsRequired().HasMaxLength(100);
      builder.Property(c => c.McpCode).HasMaxLength(100);
      builder.Property(c => c.Group).IsRequired().HasMaxLength(100);
      builder.Property(c => c.Description).HasMaxLength(500);

      builder.HasIndex(x => x.Code).IsUnique();

      var seedData = Enum.GetValues(typeof(ACmd))
        .Cast<ACmd>()
        .Select((cmd, index) => new CommandDef {
          Id = (int)cmd,
          Code = cmd.ToString(),
          McpCode = cmd.McpCode(),
          Group = cmd.Group(),
          Description = cmd.Described()          
        })
        .ToList();

      builder.HasData(seedData);
    }
  }

  public enum ACmd {
    CmdHelp = 11,   // in Summary Tools.                
  
  }

  
  public static class ACmdExts {
    public static string McpCode(this ACmd cmdType) {
      return cmdType switch {
        ACmd.CmdHelp => CmdExts.CmdHelp,  // fill in till we have a server.
        _ => $"No description available for {cmdType}"
      };
    }
    public static string Group(this ACmd cmdType) {
      return cmdType switch {
        ACmd.CmdHelp => CmdExts.CmdGroupQuery, 

        _ => "DefaultGroup"
      };
    }
    public static string Described(this ACmd cmdType) {
      return cmdType switch {
        ACmd.CmdHelp => CmdExts.CmdHelpDesc,  

        _ => $"No description available for {cmdType}"
      };
    }

  }

  public static class CmdExts {
    public static string CmdGroupQuery = "query";
    public static string CmdHelp = "help";
    public static string CmdHelpDesc = "Displays help information";
  }

}
