using Foothold.Core.Entities;
using Foothold.Core.Service;
using MCPSharp;
using System.ComponentModel;

namespace Foothold.Core.Tools {

  /// <summary>
  /// Setting up desks and who sits at them, and giving them work. Which tools a role has, and which role a desk has, can
  /// only be set in the app.
  /// </summary>
  public class ManagementTools {
    private static ISummaryToolsHandler GetTools() => DiBridgeService.GetService<ISummaryToolsHandler>();

    [McpTool(CmdExts.CmdAddWorkGroup, CmdExts.CmdAddWorkGroupDesc)]
    public static async Task<string> AddWorkGroup(
      [Description("Item id of the work group to put it in. A project folder or a folder inside one is fine too")] int workGroupId,
      [Description("Name of the new work group")] string name
    ) => await GetTools().AddWorkGroup(workGroupId, name);

    [McpTool(CmdExts.CmdAddDeskRole, CmdExts.CmdAddDeskRoleDesc)]
    public static async Task<string> AddDeskRole(
      [Description("Item id of the DeskRoles folder")] int deskRolesId,
      [Description("Name of the role")] string name
    ) => await GetTools().AddDeskRole(deskRolesId, name);

    [McpTool(CmdExts.CmdAddDesk, CmdExts.CmdAddDeskDesc)]
    public static async Task<string> AddDesk(
      [Description("Item id of the work group to put it in")] int workGroupId,
      [Description("Name of the desk")] string name
    ) => await GetTools().AddDesk(workGroupId, name);

    [McpTool(CmdExts.CmdAddTodo, CmdExts.CmdAddTodoDesc)]
    public static async Task<string> AddTodo(
      [Description("Item id of the desk that should do it")] int deskId,
      [Description("Short name of the todo")] string name,
      [Description("What to do, as plain text. Whoever does it knows only this and refItemId, so say all that it takes")] string prompt,
      [Description("Item id of what it is about, 0 for none")] int refItemId = 0
    ) => await GetTools().AddTodo(deskId, name, prompt, refItemId);

    [McpTool(CmdExts.CmdSetTodoReady, CmdExts.CmdSetTodoReadyDesc)]
    public static async Task<string> SetTodoReady(
      [Description("Id of the todo")] int todoId
    ) => await GetTools().SetTodoReady(todoId);

    [McpTool(CmdExts.CmdAddTeam, CmdExts.CmdAddTeamDesc)]
    public static async Task<string> AddTeam(
      [Description("Item id of the team to put it in")] int teamId,
      [Description("Name of the new team")] string name
    ) => await GetTools().AddTeam(teamId, name);

    [McpTool(CmdExts.CmdAddTeamMember, CmdExts.CmdAddTeamMemberDesc)]
    public static async Task<string> AddTeamMember(
      [Description("Item id of the team to put it in")] int teamId,
      [Description("Name of the member")] string name
    ) => await GetTools().AddTeamMember(teamId, name);
  }
}
