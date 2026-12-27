using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;

namespace Foothold.Core.Models {
  public class RoleModel {
    public string Desk { get; set; } = string.Empty;
    public string Operator { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<RoleCommand> RoleCommands { get; set; } = new List<RoleCommand>();
  }

  public class RoleCommand {
    public ACmd CommandType { get; set; }
    public string Command { get; set; } = string.Empty;
    public RoleCommand(ACmd command) {
      CommandType = command;
      Command = command.McpCode() ?? string.Empty;
    }
  }

  public static class RolesExts {

    public static RoleModel AsRoleModel(this ItemDto roleItem, string deskName, string operatorName) {

      var roleCommandsProp = roleItem.Properties.FirstOrDefault(p => p.Name == Cx.ItRoleCommands);
      var roleCmdPropValue = roleCommandsProp?.Value ?? string.Empty;
      var roleCommands = roleCmdPropValue.Split(',', StringSplitOptions.RemoveEmptyEntries)
              .Select(s => int.TryParse(s, out int id) ? id : (int?)null)
              .Where(id => id.HasValue)
              .Select(id => id!.Value)
              .ToHashSet();      

      var role = new RoleModel {
        Desk = deskName,
        Operator = operatorName,
        Role = roleItem.Name
      };

      foreach(var cmdId in roleCommands) {
        if (Enum.IsDefined(typeof(ACmd), cmdId)) {
          var cmdType = (ACmd)cmdId;
          role.RoleCommands.Add(new RoleCommand(cmdType));
        }
      }

      return role;
    }

    public static RoleModel WithCommand(this RoleModel roleModel, ACmd command) {
      roleModel.RoleCommands.Add(new RoleCommand(command));
      return roleModel;
    }

    public static string DeskRoleToString(AItemType deskRole) {
      return deskRole switch {                
        _ => ""
      };
    }

  }


}
