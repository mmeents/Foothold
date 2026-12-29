using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;

namespace Foothold.Core.Handlers.Items {

  // For the app's menu only. Not in ACmd, so no agent can be given them.

  /// <summary>Adds an item that lives in the database, where ItemRulesExt allows it.</summary>
  public record AddChildItemCommand(int ParentId, AItemType Type, string Name) : IMcpRequest, IRequest<ItemDto>;

  /// <summary>
  /// Removes an item and everything below it. In the database it is archived. A file or folder goes to the recycle
  /// bin, with a file's text in the ChangeLog too. A project folder is only taken out of Foothold: its files stay,
  /// and adding it again brings its items back. Returns how many items it took.
  /// </summary>
  public record RemoveItemCommand(int ItemId) : IMcpRequest, IRequest<int>;

  public class AddChildItemCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<AddChildItemCommand, ItemDto> {

    public async Task<ItemDto> Handle(AddChildItemCommand request, CancellationToken cancellationToken) {
      var parent = await context.Items.AsNoTracking()
        .FirstOrDefaultAsync(i => i.Id == request.ParentId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.ParentId} was not found.");
      var parentType = (AItemType)parent.ItemTypeId;
      if (!parentType.AddableTypes().Contains(request.Type))
        throw new InvalidOperationException($"A {request.Type} doesn't go under a {parentType}.");
      var name = request.Name.Trim();
      if (name.Length == 0) throw new ArgumentException("Give it a name.");

      var item = await mediator.Send(new CreateItemCommand(parent.Id, (int)request.Type, name,
        ItemPathExt.NewPath(request.Type, name, parent.FilePath), null, parent.MachineId), cancellationToken)
        ?? throw new InvalidOperationException($"{name} could not be added.");
      context.AddChange(item.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await mediator.Publish(new ItemsChangedNotification([parent.Id]), cancellationToken);
      return item;
    }
  }

  public class RemoveItemCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<RemoveItemCommand, int> {

    public async Task<int> Handle(RemoveItemCommand request, CancellationToken cancellationToken) {
      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      await context.LockScans(session.MachineId, cancellationToken);         // or a scan could bring files back halfway

      var item = await context.Items.Include(i => i.Parent)
        .FirstOrDefaultAsync(i => i.Id == request.ItemId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.ItemId} was not found.");
      var type = (AItemType)item.ItemTypeId;
      if (!type.CanBeRemoved((AItemType?)item.Parent?.ItemTypeId))
        throw new InvalidOperationException($"{item.Name} is part of Foothold's own setup and can't be removed.");
      if (type.IsOnDisk() && (item.MachineId != session.MachineId || string.IsNullOrWhiteSpace(item.FilePath)))
        throw new InvalidOperationException($"{item.Name} is not on this machine.");

      var (text, isSecret) = type == AItemType.RelativeFileModel ? await ReadText(item, cancellationToken) : ("", false);
      context.AddChange(item.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Removed, text, null, isSecret);

      item.IsArchived = true;
      var count = 1;
      var parents = new List<int> { item.Id };
      while (parents.Count > 0) {
        var level = parents;
        var children = await context.Items
          .Where(i => i.ParentId != null && level.Contains(i.ParentId.Value) && !i.IsArchived)
          .ToListAsync(cancellationToken);
        foreach (var child in children) child.IsArchived = true;
        count += children.Count;
        parents = children.Select(c => c.Id).ToList();
      }
      await context.SaveChangesAsync(cancellationToken);

      if (type.IsOnDisk()) Recycle(item.FilePath!, type);                    // before the commit: if it fails, nothing changed
      await transaction.CommitAsync(cancellationToken);
      if (item.ParentId is int parentId) await publisher.Publish(new ItemsChangedNotification([parentId]), cancellationToken);
      return count;
    }

    private async Task<(string Text, bool IsSecret)> ReadText(Item item, CancellationToken cancellationToken) {
      var page = new ItemPageDto { MachineId = item.MachineId, FilePath = item.FilePath };
      if (await context.WhyFileBlocked(page, session.MachineId, cancellationToken) != null) return ("", true);
      var (text, _) = await TextFileReader.ReadAsync(item.FilePath!, cancellationToken);
      return (text ?? "", false);
    }

    private static void Recycle(string path, AItemType type) {
      if (type == AItemType.RelativeFolderModel) {
        if (Directory.Exists(path)) FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
      } else {
        if (File.Exists(path)) FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
      }
    }
  }
}
