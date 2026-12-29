using Foothold.Core.Entities;
using Foothold.Core.Enums;

namespace Foothold.Core.Service {

  /// <summary>Claude Code's CLI. It is given a model by key, so the list is kept here. Others can be added in the tree.</summary>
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
  }
}
