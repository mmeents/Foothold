using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;

namespace Foothold.Core.Service {

  /// <summary>
  /// xAI's Grok CLI, found through PATH. It keeps its own list of MCP servers, so footholdmcp has to be added to that
  /// once, with "grok mcp add".
  /// </summary>
  public sealed class GrokGateway : IGatewayService {
    private const string Command = "grok";

    public AItemType GatewayType => AItemType.PresenceGrokGatewayModel;
    public bool IsLive => true;

    public async Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken) {
      var text = await CliRunner.RunAsync(Command, ["models"], AppPathExt.GrokWorkingPath, null, TimeSpan.FromSeconds(30), cancellationToken);
      var models = ParseModels(text);
      // Never an empty list: a sync would take that to mean that every model is gone.
      return models.Count > 0 ? models : throw new InvalidOperationException($"grok models listed no models. It said: {text.Clip(300)}");
    }

    public async Task<string> ChatAsync(Item gateway, Item model, string prompt, CancellationToken cancellationToken) {
      var file = Path.Combine(Path.GetTempPath(), $"grok-{Guid.NewGuid():N}.md");
      try {
        await File.WriteAllTextAsync(file, prompt, cancellationToken);
        return await CliRunner.RunAsync(Command, ChatArguments(model.Prop(Cx.ItModelKey), file), AppPathExt.GrokWorkingPath, null, null, cancellationToken);
      } finally {
        File.Delete(file);
      }
    }

    /// <summary>Anything that isn't allowed here is refused without asking, and what could change files or run things is taken away.</summary>
    public static string[] ChatArguments(string modelKey, string promptFile) => [
      "--prompt-file", promptFile,
      "--model", modelKey,
      "--output-format", "plain",
      "--no-memory", "--no-auto-update", "--no-plan",
      "--max-turns", "40",
      "--permission-mode", "dontAsk",
      "--allow", $"mcp__{Cx.McpServerName}__*",
      "--disallowed-tools", "web_search,web_fetch,run_terminal_cmd,search_replace,todo_write,task"
    ];

    /// <summary>One model a line, after a "-", or a "*" for the one marked (default). Other lines are talk.</summary>
    public static List<GatewayModel> ParseModels(string output) {
      const string mark = "(default)";
      var models = new List<GatewayModel>();
      foreach (var line in output.Split('\n').Select(l => l.Trim())) {
        if (!line.StartsWith('-') && !line.StartsWith('*')) continue;
        var name = line[1..].Trim();
        if (name.EndsWith(mark, StringComparison.OrdinalIgnoreCase)) name = name[..^mark.Length].Trim();
        if (name.Length > 0) models.Add(new GatewayModel(name, name));
      }
      return models;
    }
  }
}
