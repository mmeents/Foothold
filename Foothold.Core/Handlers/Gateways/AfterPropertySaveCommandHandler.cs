using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Gateways {

  /// <summary>
  /// Does what a saved property asks for: turning a gateway on or off, or listing its models again. Both ways to
  /// save one end here, the app's and the tool's. Send it once, after all of an item's properties are saved.
  /// </summary>
  /// <returns>What the user should know, or null. The values are saved by then, so a problem is told, not thrown.</returns>
  public record AfterPropertySaveCommand(int ItemId, IReadOnlyCollection<string> Names, int CommandId = ChangeLogExt.FromApp)
    : IRequest<string?>;

  public class AfterPropertySaveCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<AfterPropertySaveCommand, string?> {

    public async Task<string?> Handle(AfterPropertySaveCommand request, CancellationToken cancellationToken) {
      var typeId = await context.Items.Where(i => i.Id == request.ItemId && !i.IsArchived)
        .Select(i => i.ItemTypeId).FirstOrDefaultAsync(cancellationToken);

      var notes = new List<string>();
      if (typeId == (int)AItemType.GatewaysModel) {
        foreach (var kind in GatewayKind.All.Where(k => request.Names.Contains(k.Switch))) {
          if (await Switch(request, kind, cancellationToken) is int added
              && await SyncModels(added, request.CommandId, cancellationToken) is { } problem)
            notes.Add($"{kind.Name} is on, but its models could not be listed yet. {problem}");
        }
      } else if (GatewayKind.Of(typeId) != null && request.Names.Contains(Cx.ItReSync)) {
        var button = await context.ItemProperties.AsNoTracking()
          .SingleAsync(p => p.ItemId == request.ItemId && p.Name == Cx.ItReSync, cancellationToken);
        if (button.Value.AsBoolean()) {
          await context.SavePropertyRow(button.Id, session.SessionId, request.CommandId, false.ToString(), button.ReferenceItemTypeId, cancellationToken);
          if (await SyncModels(request.ItemId, request.CommandId, cancellationToken) is { } problem)
            notes.Add($"The models could not be listed. {problem}");
        }
      }
      return notes.Count == 0 ? null : string.Join(Environment.NewLine, notes);
    }

    /// <summary>
    /// Makes the gateway item follow its switch. Off archives it with its models, and on brings the same rows back,
    /// because team members refer to a model by its id. Returns the gateway's id when it was turned on.
    /// </summary>
    private async Task<int?> Switch(AfterPropertySaveCommand request, GatewayKind kind, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockScans(session.MachineId, cancellationToken);         // or two processes could both add it

      var parent = await context.Items.AsNoTracking().Include(i => i.Properties)
        .SingleAsync(i => i.Id == request.ItemId, cancellationToken);
      var isOn = parent.Prop(kind.Switch).AsBoolean();
      var gateway = await context.Items
        .Where(i => i.ParentId == parent.Id && i.ItemTypeId == (int)kind.Type)
        .OrderBy(i => i.IsArchived).ThenByDescending(i => i.Id)
        .FirstOrDefaultAsync(cancellationToken);
      var wasOn = gateway is { IsArchived: false };
      if (isOn == wasOn) return null;

      if (gateway == null) {
        gateway = await context.AddGatewayRow(parent.Id, parent.MachineId, kind.Type, kind.Name, cancellationToken);
      } else {
        gateway.IsArchived = !isOn;
        var models = await context.Items
          .Where(i => i.ParentId == gateway.Id && i.ItemTypeId == (int)kind.ModelType)
          .ToListAsync(cancellationToken);
        foreach (var model in models) model.IsArchived = !isOn;
      }
      if (isOn) context.AddChange(gateway.Id, session.SessionId, request.CommandId, ChangeLogExt.Added, null, "");
      else context.AddChange(gateway.Id, session.SessionId, request.CommandId, ChangeLogExt.Removed, "", null);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await mediator.Publish(new ItemsChangedNotification([parent.Id]), cancellationToken);
      return isOn ? gateway.Id : null;
    }

    private async Task<string?> SyncModels(int gatewayId, int commandId, CancellationToken cancellationToken) {
      try {
        await mediator.Send(new SyncGatewayModelsCommand(gatewayId, commandId), cancellationToken);
        return null;
      } catch (Exception ex) when (ex is not OperationCanceledException) {
        context.ChangeTracker.Clear();                           // or the next gateway's save could take half of this one along
        return ex.Message;
      }
    }
  }
}
