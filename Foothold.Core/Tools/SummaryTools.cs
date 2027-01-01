using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Service;
using MCPSharp;
using System.ComponentModel;

namespace Foothold.Core.Tools {
  public class SummaryTools {
    private static ISummaryToolsHandler GetTools() => DiBridgeService.GetService<ISummaryToolsHandler>();

    [McpTool(CmdExts.CmdHelp, CmdExts.CmdHelpDesc)]
    public static async Task<string> Help() => await GetTools().Help();

    [McpTool(CmdExts.CmdListProjects, CmdExts.CmdListProjectsDesc)]
    public static async Task<string> ListProjects() => await GetTools().ListProjects();

    [McpTool(CmdExts.CmdSearch, CmdExts.CmdSearchDesc)]
    public static async Task<string> Search(
      [Description("Part of the item's name")] string query,
      [Description("Only items of this type id, 0 means all types")] int byType = 0,
      [Description("Most results to return, up to 100")] int maxResults = 20,
      [Description("First match to return. Pass Next from the page before")] int start = 1
    ) => await GetTools().Search(query, byType, maxResults, start);

    [McpTool(CmdExts.CmdSearchContent, CmdExts.CmdSearchContentDesc)]
    public static async Task<string> SearchContent(
      [Description("Text to find, part of one line")] string text,
      [Description("Item id of a project folder, folder, file or other item to look in and below, 0 means everywhere")] int inItemId = 0,
      [Description("Only items with this in their name, such as .cs. Empty for all")] string nameContains = "",
      [Description("True to tell capitals from small letters")] bool matchCase = false,
      [Description("Most items to return, up to 100")] int maxResults = 20,
      [Description("First matching item to return. Pass Next from the page before")] int start = 1
    ) => await GetTools().SearchContent(text, inItemId, nameContains, matchCase, maxResults, start);

    [McpTool(CmdExts.CmdGetItem, CmdExts.CmdGetItemDesc)]
    public static async Task<string> GetItem(
      [Description("Item id to read")] int id,
      [Description("First content line to return")] int startLine = 1,
      [Description("First child node to return")] int startNode = 1,
      [Description("Name of a property to read in full, when the list shows IsCut. Empty for the item itself")] string property = ""
    ) => await GetTools().GetItem(id, startLine, startNode, property);

    [McpTool(CmdExts.CmdGetItemType, CmdExts.CmdGetItemTypeDesc)]
    public static async Task<string> GetItemType(
      [Description("Item type id, or 0 for all groups and tree types")] int itemTypeId = 0      
    ) => await GetTools().GetItemType(itemTypeId);

    [McpTool(CmdExts.CmdReplaceContent, CmdExts.CmdReplaceContentDesc)]
    public static async Task<string> ReplaceContent(
      [Description("Item Id to replace content for")] int itemId,
      [Description("The old text to be replaced")] string oldText,
      [Description("The new text to replace with")] string newText,
      [Description("The expected hash of the content, use empty string to disregard.")] string expectedHash
    ) => await GetTools().ReplaceContent(itemId, oldText, newText, expectedHash);

    [McpTool(CmdExts.CmdAppendItemContent, CmdExts.CmdAppendItemContentDesc)]
    public static async Task<string> AppendItemContent(
      [Description("Item id to add to")] int itemId,
      [Description("Lines to add after the last one")] string text,
      [Description("ContentHash from getItem or the last edit. Empty skips the check")] string expectedHash = ""
    ) => await GetTools().AppendItemContent(itemId, text, expectedHash);

    [McpTool(CmdExts.CmdDeleteItemContentLines, CmdExts.CmdDeleteItemContentLinesDesc)]
    public static async Task<string> DeleteItemContentLines(
      [Description("Item id to delete lines from")] int itemId,
      [Description("First line to delete")] int startLine,
      [Description("Last line to delete. 0 deletes only startLine")] int endLine,
      [Description("ContentHash from getItem or the last edit. Required")] string expectedHash
    ) => await GetTools().DeleteItemContentLines(itemId, startLine, endLine, expectedHash);

    [McpTool(CmdExts.CmdUpdateItemContent, CmdExts.CmdUpdateItemContentDesc)]
    public static async Task<string> UpdateItemContent(
      [Description("Item id to overwrite the content of")] int itemId,
      [Description("All of the new text")] string text,
      [Description("ContentHash from getItem or the last edit. Required unless the content is empty")] string expectedHash
    ) => await GetTools().UpdateItemContent(itemId, text, expectedHash);

    [McpTool(CmdExts.CmdUpdateItemName, CmdExts.CmdUpdateItemNameDesc)]
    public static async Task<string> UpdateItemName(
      [Description("Item id to rename")] int itemId,
      [Description("The new name. For a file with its extension, no path")] string name
    ) => await GetTools().UpdateItemName(itemId, name);

    [McpTool(CmdExts.CmdUpdateItemProperty, CmdExts.CmdUpdateItemPropertyDesc)]
    public static async Task<string> UpdateItemProperty(
      [Description("Item id that has the property")] int itemId,
      [Description("The property's name")] string property,
      [Description("The new value. Empty clears it")] string value
    ) => await GetTools().UpdateItemProperty(itemId, property, value);

    [McpTool(CmdExts.CmdAddFile, CmdExts.CmdAddFileDesc)]
    public static async Task<string> AddFile(
      [Description("Item id of the project folder or folder to put it in")] int parentId,
      [Description("File name with its extension, no path")] string name,
      [Description("All of the file's text")] string text
    ) => await GetTools().AddFile(parentId, name, text);

    [McpTool(CmdExts.CmdAddFolder, CmdExts.CmdAddFolderDesc)]
    public static async Task<string> AddFolder(
      [Description("Item id of the project folder or folder to put it in")] int parentId,
      [Description("Folder name, no path")] string name
    ) => await GetTools().AddFolder(parentId, name);

  }
}
