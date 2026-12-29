using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Documentation;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.ItemTypes;
using Foothold.Core.Handlers.Testing;
using Foothold.Core.Handlers.Todos;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Foothold.Core.Tools {

  public interface ISummaryToolsHandler {
    Task<string> Help();
    Task<string> ListProjects();
    Task<string> Search(string query, int byType, int maxResults, int Start);
    Task<string> SearchContent(string text, int inItemId, string nameContains, bool matchCase, int maxResults, int start);
    Task<string> GetItem(int id, int startLine, int startNode, string property);
    Task<string> GetItemType(int itemTypeId);
    Task<string> ReplaceContent(int id, string oldText, string newText, string contentHash);
    Task<string> AppendItemContent(int id, string text, string contentHash);
    Task<string> DeleteItemContentLines(int id, int startLine, int endLine, string contentHash);
    Task<string> UpdateItemContent(int id, string text, string contentHash);
    Task<string> UpdateItemName(int id, string name);
    Task<string> UpdateItemProperty(int id, string property, string value);
    Task<string> AddFile(int parentId, string name, string text);
    Task<string> AddFolder(int parentId, string name);
    Task<string> CheckIn(int todoId);
    Task<string> CompleteTodo(int todoId, string note, int producedItemId);
    Task<string> RejectTodo(int todoId, string reason);
    Task<string> ReviewPass(int todoId, string notes);
    Task<string> ReviewFail(int todoId, string notes, string changeRequest);
    Task<string> RunTests(int testSuiteId);
  }

  public class SummaryToolsHandler(IServiceScopeFactory scopeFactory, ToolGuard guard, ILogger<SummaryToolsHandler> logger) : ISummaryToolsHandler {

    public Task<string> Help() => RunTool(ACmd.CmdHelp, new HelpQuery(null));

    public Task<string> ListProjects() => RunTool(ACmd.CmdListProjects, new ListProjectsQuery());

    public Task<string> Search(string query, int byType, int maxResults, int Start) =>
      RunTool(ACmd.CmdSearch, new SearchItemsQuery(query, byType, maxResults, Start));

    public Task<string> SearchContent(string text, int inItemId, string nameContains, bool matchCase, int maxResults, int start) =>
      RunTool(ACmd.CmdSearchContent, new SearchContentQuery(text, inItemId, nameContains, matchCase, maxResults, start));

    public Task<string> GetItem(int id, int startLine, int startNode, string property) =>
      RunTool(ACmd.CmdGetItem, new GetItemQuery(id, startLine, startNode, property));

    public Task<string> GetItemType(int itemTypeId) =>
      RunTool(ACmd.CmdGetItemType, new GetItemTypesQuery(itemTypeId));

    public Task<string> ReplaceContent(int id, string oldText, string newText, string contentHash) =>
      RunTool(ACmd.CmdReplaceContent, new ReplaceContentCommand(id, oldText, newText, contentHash));

    public Task<string> AppendItemContent(int id, string text, string contentHash) =>
      RunTool(ACmd.CmdAppendItemContent, new AppendItemContentCommand(id, text, contentHash));

    public Task<string> DeleteItemContentLines(int id, int startLine, int endLine, string contentHash) =>
      RunTool(ACmd.CmdDeleteItemContentLines, new DeleteItemContentLinesCommand(id, startLine, endLine, contentHash));

    public Task<string> UpdateItemContent(int id, string text, string contentHash) =>
      RunTool(ACmd.CmdUpdateItemContent, new UpdateItemContentCommand(id, text, contentHash));

    public Task<string> UpdateItemName(int id, string name) =>
      RunTool(ACmd.CmdUpdateItemName, new UpdateItemNameCommand(id, name));

    public Task<string> UpdateItemProperty(int id, string property, string value) =>
      RunTool(ACmd.CmdUpdateItemProperty, new UpdateItemPropertyCommand(id, property, value));

    public Task<string> AddFile(int parentId, string name, string text) =>
      RunTool(ACmd.CmdAddFile, new AddFileCommand(parentId, name, text));

    public Task<string> AddFolder(int parentId, string name) =>
      RunTool(ACmd.CmdAddFolder, new AddFolderCommand(parentId, name));

    public Task<string> CheckIn(int todoId) => RunTool(ACmd.CmdCheckIn, new CheckInCommand(todoId));

    public Task<string> CompleteTodo(int todoId, string note, int producedItemId) =>
      RunTool(ACmd.CmdCompleteTodo, new CompleteTodoCommand(todoId, note, producedItemId));

    public Task<string> RejectTodo(int todoId, string reason) =>
      RunTool(ACmd.CmdRejectTodo, new RejectTodoCommand(todoId, reason));

    public Task<string> ReviewPass(int todoId, string notes) =>
      RunTool(ACmd.CmdReviewPass, new ReviewPassCommand(todoId, notes));

    public Task<string> ReviewFail(int todoId, string notes, string changeRequest) =>
      RunTool(ACmd.CmdReviewFail, new ReviewFailCommand(todoId, notes, changeRequest));

    public Task<string> RunTests(int testSuiteId) =>
      RunTool(ACmd.CmdRunTests, new RunTestsCommand(testSuiteId, (int)ACmd.CmdRunTests));


    /// <summary>
    /// Every tool goes through here: one scope, one envelope, one place for errors, and the guard that keeps an agent
    /// to its desk's tools.
    /// </summary>
    private async Task<string> RunTool<T>(ACmd cmd, IRequest<T> request) {
      var op = cmd.McpCode();
      try {
        using var scope = scopeFactory.CreateScope();
        if (await guard.WhyLocked(scope.ServiceProvider.GetRequiredService<FootholdDb>(), cmd, request) is { } reason) {
          logger.LogWarning("{Tool} refused: {Reason}", op, reason);
          return McpOpResult.CreateFailure(op, reason).ToMcpJson();
        }
        var result = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
        return (result == null
          ? McpOpResult.CreateFailure(op, "Not found. It may have been archived or deleted.")
          : McpOpResult.CreateSuccess(op, result)).ToMcpJson();
      } catch (Exception ex) {
        logger.LogError(ex, "{Tool} failed", op);
        return McpOpResult.CreateFailure(op, ex.Message, ex).ToMcpJson();
      }
    }


  }
}
