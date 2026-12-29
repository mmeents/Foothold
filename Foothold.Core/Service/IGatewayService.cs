using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;

namespace Foothold.Core.Service {

  /// <param name="Key">What the gateway calls the model in a request. Models are matched by this, never by name.</param>
  /// <param name="Details">Everything the gateway said about it, as JSON.</param>
  public record GatewayModel(string Key, string Name, string? Details = null);

  /// <summary>One kind of gateway: which models it has, and how to put one to work.</summary>
  public interface IGatewayService {
    AItemType GatewayType { get; }

    /// <summary>
    /// True when the list comes from the gateway itself, so a model that isn't in it is gone. False for a list kept
    /// here, which only ever adds: the owner may know models that it doesn't.
    /// </summary>
    bool IsLive { get; }

    /// <param name="gateway">With its properties loaded.</param>
    Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken);

    /// <summary>
    /// Has a model work on a prompt until it is done, which can take long, and returns what it said at the end. The
    /// work itself is what it did through Foothold's tools meanwhile.
    /// </summary>
    /// <param name="gateway">With its properties loaded.</param>
    /// <param name="model">With its properties loaded.</param>
    Task<string> ChatAsync(Item gateway, Item model, string prompt, CancellationToken cancellationToken);
  }

  /// <param name="Switch">The property on the Gateways item that turns it on.</param>
  public sealed record GatewayKind(AItemType Type, AItemType ModelType, string Switch, string Name) {

    public static readonly IReadOnlyList<GatewayKind> All = [
      new(AItemType.PresenceLmStudioGatewayModel, AItemType.PresModelLmStudioModel, Cx.ItHasLmStudioPresence, "LM Studio Gateway"),
      new(AItemType.PresenceClaudeGatewayModel, AItemType.PresModelClaudeModel, Cx.ItHasClaudePresence, "Claude Gateway"),
      new(AItemType.PresenceGrokGatewayModel, AItemType.PresModelGrokModel, Cx.ItHasGrokPresence, "Grok Gateway")
    ];

    public static GatewayKind? Of(int itemTypeId) => All.FirstOrDefault(k => (int)k.Type == itemTypeId);
  }
}
