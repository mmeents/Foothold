using Foothold.Core.Entities;
using Foothold.Core.Service;
using MCPSharp;
using System.ComponentModel;

namespace Foothold.Core.Tools {

  /// <summary>How an agent starts and ends the todo it was given.</summary>
  public class TodoTools {
    private static ISummaryToolsHandler GetTools() => DiBridgeService.GetService<ISummaryToolsHandler>();

    [McpTool(CmdExts.CmdCheckIn, CmdExts.CmdCheckInDesc)]
    public static async Task<string> CheckIn(
      [Description("Id of the todo you were given")] int todoId
    ) => await GetTools().CheckIn(todoId);

    [McpTool(CmdExts.CmdCompleteTodo, CmdExts.CmdCompleteTodoDesc)]
    public static async Task<string> CompleteTodo(
      [Description("Id of the todo you are working on")] int todoId,
      [Description("What you did, and what the next desk needs to know")] string note,
      [Description("Item id of what you made, 0 for none")] int producedItemId = 0
    ) => await GetTools().CompleteTodo(todoId, note, producedItemId);

    [McpTool(CmdExts.CmdRejectTodo, CmdExts.CmdRejectTodoDesc)]
    public static async Task<string> RejectTodo(
      [Description("Id of the todo you are working on")] int todoId,
      [Description("Why it can't be done as asked")] string reason
    ) => await GetTools().RejectTodo(todoId, reason);

    [McpTool(CmdExts.CmdReviewPass, CmdExts.CmdReviewPassDesc)]
    public static async Task<string> ReviewPass(
      [Description("Id of the todo you are working on")] int todoId,
      [Description("Your review, may be empty")] string reviewNotes = ""
    ) => await GetTools().ReviewPass(todoId, reviewNotes);

    [McpTool(CmdExts.CmdReviewFail, CmdExts.CmdReviewFailDesc)]
    public static async Task<string> ReviewFail(
      [Description("Id of the todo you are working on")] int todoId,
      [Description("Your review")] string reviewNotes,
      [Description("What has to change before it can pass")] string changeRequest
    ) => await GetTools().ReviewFail(todoId, reviewNotes, changeRequest);
  }
}
