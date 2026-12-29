using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Items {

  /// <summary>Renames any item. A file or folder is renamed on disk too, and the paths below a folder follow.</summary>
  public record UpdateItemNameCommand(int ItemId, string? Name) : IMcpRequest, IRequest<RenamedItemDto>;

  public class UpdateItemNameCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<UpdateItemNameCommand, RenamedItemDto> {

    public async Task<RenamedItemDto> Handle(UpdateItemNameCommand request, CancellationToken cancellationToken) {
      var name = request.Name?.Trim() ?? "";
      if (name.Length == 0) throw new ArgumentException("name is empty.");
      var item = await context.Items.AsNoTracking()
        .Where(i => i.Id == request.ItemId && !i.IsArchived)
        .FirstOrDefaultAsync(cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.ItemId} was not found.");

      const int cmd = (int)ACmd.CmdUpdateItemName;
      Item renamed;
      if (((AItemType)item.ItemTypeId).IsOnDisk()) {
        await CheckFile(item, name, cancellationToken);
        renamed = await context.SaveFileItem(item.Id, session.MachineId, session.SessionId, name, null, cmd, cancellationToken);
      } else {
        renamed = await context.SaveItemRow(item.Id, session.SessionId, cmd, name, item.FilePath, item.ItemTypeId, item.Content, cancellationToken);
      }
      return new RenamedItemDto(renamed.Id, renamed.Name, renamed.FilePath);
    }

    // Both ways: a rename must not open up a protected file, nor make one disappear from the tree.
    private async Task CheckFile(Item item, string name, CancellationToken cancellationToken) {
      ItemFileExt.CheckName(name);
      if (string.IsNullOrWhiteSpace(item.FilePath)) throw new InvalidOperationException($"Item {item.Id} has no file path.");
      var newPath = Path.Combine(Path.GetDirectoryName(item.FilePath)!, name);
      foreach (var path in new[] { item.FilePath, newPath }) {
        var blocked = await context.WhyFileBlocked(new ItemPageDto { MachineId = item.MachineId, FilePath = path }, session.MachineId, cancellationToken);
        if (blocked != null) throw new InvalidOperationException(blocked);
      }
      var isFolder = item.ItemTypeId == (int)AItemType.RelativeFolderModel;
      if (await context.IsIgnored(newPath, isFolder, session.MachineId, cancellationToken))
        throw new InvalidOperationException($"This project ignores '{name}', so the item would disappear. Use another name.");
    }
  }
}
