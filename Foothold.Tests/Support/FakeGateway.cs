using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Service;

namespace Foothold.Tests.Support {

  /// <summary>Stands in for LM Studio and the Grok CLI, which a test machine may not have.</summary>
  public sealed class FakeGateway(AItemType type) : IGatewayService {
    public static readonly FakeGateway LmStudio = new(AItemType.PresenceLmStudioGatewayModel);
    public static readonly FakeGateway Grok = new(AItemType.PresenceGrokGatewayModel);

    public string[] Keys { get; set; } = [];
    public string? Problem { get; set; }

    public AItemType GatewayType => type;
    public bool IsLive => true;

    public Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken) =>
      Problem != null
        ? throw new InvalidOperationException(Problem)
        : Task.FromResult(Keys.Select(k => new GatewayModel(k, "Name of " + k, "{}")).ToList());
  }
}
