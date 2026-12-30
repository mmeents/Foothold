using Foothold.Core.Entities;
using Foothold.Core.Service;
using MCPSharp;
using System.ComponentModel;

namespace Foothold.Core.Tools {

  /// <summary>Making patterns and drawing from them. A draw is for the todo that the agent checked in with.</summary>
  public class PatternTools {
    private static ISummaryToolsHandler GetTools() => DiBridgeService.GetService<ISummaryToolsHandler>();

    [McpTool(CmdExts.CmdAddPattern, CmdExts.CmdAddPatternDesc)]
    public static async Task<string> AddPattern(
      [Description("Item id of the organization, project folder or folder to put it in")] int folderId,
      [Description("Name of the pattern")] string name
    ) => await GetTools().AddPattern(folderId, name);

    [McpTool(CmdExts.CmdAddPatDimension, CmdExts.CmdAddPatDimensionDesc)]
    public static async Task<string> AddPatDimension(
      [Description("Item id of the pattern")] int patternId,
      [Description("Name of the dimension, such as Mood")] string name,
      [Description("Its options with commas between them. Put one that has a comma in it in double quotes")] string options = ""
    ) => await GetTools().AddPatDimension(patternId, name, options);

    [McpTool(CmdExts.CmdAddPatDimOption, CmdExts.CmdAddPatDimOptionDesc)]
    public static async Task<string> AddPatDimOption(
      [Description("Item id of the dimension")] int dimensionId,
      [Description("The option. All of the text is one option")] string option
    ) => await GetTools().AddPatDimOption(dimensionId, option);

    [McpTool(CmdExts.CmdGetNextDraw, CmdExts.CmdGetNextDrawDesc)]
    public static async Task<string> GetNextDraw(
      [Description("Item id of the pattern")] int patternId
    ) => await GetTools().GetNextDraw(patternId);

    [McpTool(CmdExts.CmdAcceptDraw, CmdExts.CmdAcceptDrawDesc)]
    public static async Task<string> AcceptDraw(
      [Description("DrawId from getNextDraw or rejectDraw")] int drawId,
      [Description("Item id of what was made from it, 0 for none")] int producedItemId = 0
    ) => await GetTools().AcceptDraw(drawId, producedItemId);

    [McpTool(CmdExts.CmdRejectDraw, CmdExts.CmdRejectDrawDesc)]
    public static async Task<string> RejectDraw(
      [Description("DrawId of the draw to replace")] int drawId
    ) => await GetTools().RejectDraw(drawId);
  }
}
