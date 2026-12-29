using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Service {

  /// <summary>A command that closes a todo. Only the one that was checked in with can be.</summary>
  public interface IClosesTodo {
    int TodoId { get; }
  }

  /// <summary>
  /// Keeps an agent to the tools of its desk's role. All it remembers is the todo that the agent checked in with. The
  /// rest is read at every call, so closing the todo locks the tools at once, and a change to the role works at once.
  /// </summary>
  /// <remarks>
  /// One per process, and an MCP client starts one process for all of its chats, so they share a check-in. It keeps
  /// an agent on its task. It is no protection against one that has other ways into the machine.
  /// </remarks>
  public sealed class ToolGuard {
    private static readonly ACmd[] AlwaysOpen = [ACmd.CmdHelp, ACmd.CmdCheckIn];
    private static readonly ACmd[] Closing = [ACmd.CmdCompleteTodo, ACmd.CmdRejectTodo, ACmd.CmdReviewPass, ACmd.CmdReviewFail];
    private volatile int _todoId;

    /// <summary>0 when nobody checked in.</summary>
    public int TodoId { get => _todoId; set => _todoId = value; }

    /// <summary>Why the agent can't use a tool now, or null when it can.</summary>
    public async Task<string?> WhyLocked(FootholdDb context, ACmd command, object request, CancellationToken cancellationToken = default) {
      if (AlwaysOpen.Contains(command)) return null;
      var checkIn = ACmd.CmdCheckIn.McpCode();
      var todoId = TodoId;
      if (todoId == 0)
        return $"{command.McpCode()} is locked. Call {checkIn} with the id of the todo you were given. If you have none, ask the owner for one.";

      var todo = await context.Items.AsNoTracking().Include(i => i.Properties).Include(i => i.Parent!).ThenInclude(p => p.Properties)
        .FirstOrDefaultAsync(i => i.Id == todoId && !i.IsArchived, cancellationToken);
      if (todo?.Parent is not { } desk || todo.PropInt(Cx.ItStatus) != (int)AItemType.TodoInProgress || desk.PropInt(Cx.ItCurrentTodo) != todoId)
        return $"Todo {todoId} is not being worked on any more, so the tools are locked. If you were given another one, call {checkIn} with its id.";

      if (request is IClosesTodo closes && closes.TodoId != todoId)
        return $"You checked in with todo {todoId}, so that is the only one you can close.";
      var tools = await ToolsOf(context, desk, cancellationToken);
      return tools.Contains(command) ? null
        : $"{command.McpCode()} is not one of this desk's tools: {string.Join(", ", tools.Select(t => t.McpCode()))}. " +
          "If the todo can't be done without it, close the todo and say so.";
    }

    /// <summary>
    /// The tools of a desk's role. Empty when it has none. On an enabled desk, which a line works on, a role that names
    /// no way to close a todo gets the two usual ones, or its agents could never finish. On a desk that is not enabled
    /// the owner can leave them out, to keep a todo open as a standing pass.
    /// </summary>
    public static async Task<IReadOnlyList<ACmd>> ToolsOf(FootholdDb context, Item desk, CancellationToken cancellationToken = default) {
      var roleId = desk.PropInt(Cx.ItDeskRole);
      var commands = await context.ItemProperties
        .Where(p => p.ItemId == roleId && p.Name == Cx.ItRoleCommands && !p.Item.IsArchived && p.Item.ItemTypeId == (int)AItemType.DeskRoleModel)
        .Select(p => p.Value).FirstOrDefaultAsync(cancellationToken) ?? "";
      var tools = commands.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(id => (ACmd)id.AsInt32()).Where(c => Enum.IsDefined(c)).Distinct().ToList();
      if (tools.Count > 0 && desk.Prop(Cx.ItEnabled).AsBoolean() && !tools.Any(t => Closing.Contains(t))) tools.AddRange([ACmd.CmdCompleteTodo, ACmd.CmdRejectTodo]);
      return tools;
    }
  }
}
