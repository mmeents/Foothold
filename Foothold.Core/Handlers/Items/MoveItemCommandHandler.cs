using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Items {

  /// <summary>
  /// Puts an item under another parent, where ItemRulesExt allows it. A file or folder moves on disk too, and keeps
  /// its id. A project folder only moves in the tree. For the app's drag and drop only. Not in ACmd, so no agent can
  /// be given it.
  /// </summary>
  public record MoveItemCommand(int ItemId, int TargetId) : IMcpRequest, IRequest<MovedItemDto>;

  public record MovedItemDto(int Id, int OldParentId, int ParentId, string? FilePath);

  public class MoveItemCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<MoveItemCommand, MovedItemDto> {

    public async Task<MovedItemDto> Handle(MoveItemCommand request, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockScans(session.MachineId, cancellationToken);         // or a scan could see it halfway

      var item = await context.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.ItemId} was not found.");
      var parent = await Find(item.ParentId ?? 0, cancellationToken);
      var target = await Find(request.TargetId, cancellationToken);
      var type = (AItemType)item.ItemTypeId;
      var targetType = (AItemType)target.ItemTypeId;
      if (parent.Id == target.Id) throw new InvalidOperationException($"{item.Name} is already in {target.Name}.");
      if (!type.CanBeMoved((AItemType)parent.ItemTypeId)) throw new InvalidOperationException($"{item.Name} can't be moved.");
      if (!type.MoveTargets().Contains(targetType)) throw new InvalidOperationException($"A {type} doesn't go under a {targetType}.");

      var targetMachine = targetType switch {
        AItemType.OrganizationModel => item.MachineId,
        AItemType.MachineModel => target.Id,
        _ => target.MachineId
      };
      if (targetMachine != item.MachineId) throw new InvalidOperationException($"{target.Name} is on another machine.");
      await CheckNotBelow(item, target, cancellationToken);
      if (type == AItemType.TodoModel) await CheckNotWorking(item, parent, cancellationToken);

      var oldPath = item.FilePath;
      if (type.IsOnDisk()) {
        await MoveOnDisk(item, type, target, cancellationToken);
      } else {
        item.FilePath = item.PathAfterMove(parent.FilePath, target.FilePath);
        if (item.FilePath != oldPath) await context.MovePathsBelow(item.Id, oldPath!, item.FilePath!, cancellationToken);
        item.Modified = DateTime.UtcNow;
      }
      item.ParentId = target.Id;
      item.Rank = await context.GetItemsNextRank(target.Id, cancellationToken);

      context.AddChange(item.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Parent,
        $"{parent.Id} {parent.Name}", $"{target.Id} {target.Name}");
      context.AddChange(item.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.FilePath, oldPath, item.FilePath);
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);

      await publisher.Publish(new ItemsChangedNotification([parent.Id, target.Id]), cancellationToken);
      return new MovedItemDto(item.Id, parent.Id, target.Id, item.FilePath);
    }

    // If the save after this fails, the disk is right, and the next scan matches the rows to it by times and size.
    private async Task MoveOnDisk(Item item, AItemType type, Item target, CancellationToken cancellationToken) {
      if (item.MachineId != session.MachineId || string.IsNullOrWhiteSpace(item.FilePath))
        throw new InvalidOperationException($"{item.Name} is not on this machine.");
      if (string.IsNullOrWhiteSpace(target.FilePath)) throw new InvalidOperationException($"{target.Name} has no file path.");

      var isFolder = type == AItemType.RelativeFolderModel;
      var path = Path.Combine(target.FilePath, item.Name);
      if (File.Exists(path) || Directory.Exists(path))
        throw new InvalidOperationException($"There is already a '{item.Name}' in {target.Name}.");
      if (await context.IsIgnored(path, isFolder, session.MachineId, cancellationToken))
        throw new InvalidOperationException($"The project it would go to ignores '{item.Name}', so it would disappear from the tree.");

      if (isFolder) {
        Directory.Move(item.FilePath, path);
        await context.MoveFilePathsBelow(session.MachineId, item.FilePath, path, cancellationToken);
      } else {
        File.Move(item.FilePath, path);
      }
      item.FilePath = path;
      item.Created = File.GetCreationTimeUtc(path);    // Windows can give a reused name its old created time
    }

    private async Task CheckNotBelow(Item item, Item target, CancellationToken cancellationToken) {
      int? at = target.Id;
      while (at is int id) {
        if (id == item.Id) throw new InvalidOperationException($"{item.Name} can't go inside itself.");
        at = await context.Items.Where(i => i.Id == id).Select(i => i.ParentId).FirstOrDefaultAsync(cancellationToken);
      }
    }

    // Its desk points at it, and its operator's tools are unlocked by that. Moving it would lock them halfway.
    private async Task CheckNotWorking(Item todo, Item desk, CancellationToken cancellationToken) {
      // The same lock as ClaimTodo, so a line can't start it while it moves.
      await context.Items.FromSql($"SELECT * FROM Items WITH (UPDLOCK) WHERE Id = {desk.Id}").AsNoTracking().ToListAsync(cancellationToken);
      var todoId = todo.Id;
      var deskId = desk.Id;
      var values = await context.ItemProperties.AsNoTracking()
        .Where(p => (p.ItemId == todoId && p.Name == Cx.ItStatus) || (p.ItemId == deskId && p.Name == Cx.ItCurrentTodo))
        .Select(p => new { p.Name, p.Value }).ToListAsync(cancellationToken);
      if (values.Any(v => v.Value == (v.Name == Cx.ItStatus ? (int)AItemType.TodoInProgress : todoId).ToString()))
        throw new InvalidOperationException($"{desk.Name} is working on {todo.Name}. Close it first.");
    }

    private async Task<Item> Find(int itemId, CancellationToken cancellationToken) =>
      await context.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {itemId} was not found.");
  }
}
