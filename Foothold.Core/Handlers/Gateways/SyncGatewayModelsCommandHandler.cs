using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Gateways {

  /// <summary>
  /// Makes a gateway's model items match what it offers, by ModelKey. One that is gone is archived, and comes back
  /// with the same id when the gateway lists it again. Names are only set once, so they can be changed.
  /// </summary>
  public record SyncGatewayModelsCommand(int GatewayId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<GatewaySyncResult>;

  /// <param name="Total">How many models the gateway has now.</param>
  public record GatewaySyncResult(int Added, int Returned, int Archived, int Total);

  public class SyncGatewayModelsCommandHandler(FootholdDb context, IEnumerable<IGatewayService> services, IPublisher publisher,
    IAppSessionService session) : IRequestHandler<SyncGatewayModelsCommand, GatewaySyncResult> {

    public async Task<GatewaySyncResult> Handle(SyncGatewayModelsCommand request, CancellationToken cancellationToken) {
      var gateway = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == request.GatewayId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.GatewayId} was not found.");
      var kind = GatewayKind.Of(gateway.ItemTypeId)
        ?? throw new InvalidOperationException($"{gateway.Name} is not a gateway with models.");
      if (gateway.MachineId != session.MachineId)
        throw new InvalidOperationException($"{gateway.Name} is on another machine. Sync it there.");

      var service = services.Single(s => s.GatewayType == kind.Type);
      var listed = (await service.GetModelsAsync(gateway, cancellationToken)).DistinctBy(m => m.Key).ToList();   // slow, so before the lock

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockScans(session.MachineId, cancellationToken);
      if (!await context.Items.AnyAsync(i => i.Id == gateway.Id && !i.IsArchived, cancellationToken))
        throw new InvalidOperationException($"{gateway.Name} was turned off meanwhile.");
      var rows = await context.Items.Include(i => i.Properties)
        .Where(i => i.ParentId == gateway.Id && i.ItemTypeId == (int)kind.ModelType)
        .OrderBy(i => i.IsArchived).ThenBy(i => i.Id)
        .ToListAsync(cancellationToken);
      var before = ActiveKeys(rows);
      var byKey = rows.ToLookup(r => r.Prop(Cx.ItModelKey));
      int added = 0, returned = 0, archived = 0;

      foreach (var model in listed) {
        var same = byKey[model.Key].ToList();                    // the ones in use first
        if (same.Count == 0) {
          var row = await context.AddGatewayRow(gateway.Id, gateway.MachineId, kind.ModelType, model.Name, cancellationToken);
          SetProp(row, Cx.ItModelKey, model.Key);
          rows.Add(row);
          same.Add(row);
          added++;
        } else if (service.IsLive && same[0].IsArchived) {       // from a list kept here, archived means not wanted
          same[0].IsArchived = false;
          returned++;
        }
        foreach (var row in same) {
          SetProp(row, Cx.ItModelName, model.Name);
          if (model.Details != null) SetProp(row, Cx.ItModelDetails, model.Details);
        }
      }

      if (service.IsLive) {
        var keys = listed.Select(m => m.Key).ToHashSet();
        foreach (var row in rows.Where(r => !r.IsArchived && !keys.Contains(r.Prop(Cx.ItModelKey)))) {
          row.IsArchived = true;
          archived++;
        }
      }

      context.AddChange(gateway.Id, session.SessionId, request.CommandId, ChangeLogExt.Models, before, ActiveKeys(rows));
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([gateway.Id]), cancellationToken);
      return new GatewaySyncResult(added, returned, archived, rows.Count(r => !r.IsArchived));
    }

    private static string ActiveKeys(IEnumerable<Item> rows) =>
      string.Join("\n", rows.Where(r => !r.IsArchived).Select(r => r.Prop(Cx.ItModelKey)).Order(StringComparer.Ordinal));

    // Not every kind of model has every property.
    private static void SetProp(Item row, string name, string value) {
      if (row.Properties.FirstOrDefault(p => p.Name == name) is not { } property) return;
      property.Value = value;
      property.ValueHash = value.ComputeHash();
    }
  }

  internal static class GatewayRowExt {
    /// <summary>
    /// Adds a gateway or model with its type's default properties. Unlike CreateItemCommand it works inside the
    /// caller's transaction.
    /// </summary>
    internal static async Task<Item> AddGatewayRow(this FootholdDb context, int parentId, int? machineId, AItemType type, string name,
        CancellationToken cancellationToken) {

      var item = new Item {
        ParentId = parentId,
        MachineId = machineId,
        ItemTypeId = (int)type,
        Name = name,
        Rank = await context.GetItemsNextRank(parentId, cancellationToken),
        Created = DateTime.UtcNow
      };
      context.Items.Add(item);
      await context.SaveChangesAsync(cancellationToken);
      await context.SyncDefaultsByModelIdAsync(item.Id, item.ItemTypeId, cancellationToken);
      return item;
    }
  }
}
