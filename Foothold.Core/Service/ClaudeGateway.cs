using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;

namespace Foothold.Core.Service {

  /// <summary>
  /// Claude Code's CLI, found through PATH. It can't list its models, so the list is kept here. Others can be added in
  /// the tree.
  /// </summary>
  public sealed class ClaudeGateway : IGatewayService {
    private static readonly GatewayModel[] Models = [
      new("claude-opus-5-6", "Opus 5.6"),
      new("claude-sonnet-5-6", "Sonnet 5.6"),
      new("claude-haiku-5-5", "Haiku 5.5"),
      new("claude-fable-5-2", "Fable 5.2")
    ];

    public AItemType GatewayType => AItemType.PresenceClaudeGatewayModel;
    public bool IsLive => false;

    public Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken) => Task.FromResult(Models.ToList());

    public Task<string> ChatAsync(Item gateway, Item model, string prompt, CancellationToken cancellationToken) =>
      CliRunner.RunAsync("claude", ChatArguments(model.Prop(Cx.ItModelKey), AppPathExt.ClaudeMcpConfig, model.Prop(Cx.ItSkipPermissions).AsBoolean()),
        AppPathExt.ClaudeWorkingPath, prompt, null, cancellationToken);

    /// <summary>
    /// The prompt comes on stdin. Foothold's tools are the only ones it has: the built-in ones are off, or it could
    /// change any file on the machine from any folder, without a role or a ChangeLog row. No other MCP servers either.
    /// </summary>
    public static string[] ChatArguments(string modelKey, string mcpConfig, bool skipPermissions) => [
      "-p",
      "--model", modelKey,
      "--output-format", "text",
      "--tools", "",
      "--strict-mcp-config",
      "--mcp-config", mcpConfig,
      "--allowedTools", $"mcp__{Cx.McpServerName}__*",
      .. skipPermissions ? new[] { "--dangerously-skip-permissions" } : []
    ];
  }
}
