using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Projects {

  /// <summary>
  /// Registers a folder on this machine as a project. The watcher finds it by itself within 15 seconds.
  /// For the app only, never a tool: project folders decide which files agents can reach.
  /// </summary>
  public record AddProjectFolderCommand(string FolderPath) : IMcpRequest, IRequest<ItemDto>;

  public class AddProjectFolderCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<AddProjectFolderCommand, ItemDto> {

    public async Task<ItemDto> Handle(AddProjectFolderCommand request, CancellationToken cancellationToken) {
      if (!Path.IsPathFullyQualified(request.FolderPath)) throw new ArgumentException("The folder path has to be a full path.");
      var root = ScanFilter.Normalize(request.FolderPath);
      if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"{root} does not exist.");
      var name = Path.GetFileName(root);
      if (name == "") throw new ArgumentException("Choose a folder, not a whole drive.");

      var machineId = session.MachineId;
      var paths = await context.Items.AsNoTracking()
        .Where(i => i.MachineId == machineId && !i.IsArchived && i.FilePath != null
          && i.ItemTypeId == (int)AItemType.ProjectFolderModel)
        .Select(i => i.FilePath!)
        .ToListAsync(cancellationToken);
      if (paths.Any(p => ScanFilter.Normalize(p).Equals(root, StringComparison.OrdinalIgnoreCase)))
        throw new InvalidOperationException($"{root} is a project folder already.");

      var item = await mediator.Send(new CreateItemCommand(
        machineId, (int)AItemType.ProjectFolderModel, name, root, null, machineId), cancellationToken)
        ?? throw new InvalidOperationException($"{root} could not be added.");
      await mediator.Publish(new ItemsChangedNotification([machineId]), cancellationToken);
      return item;
    }
  }
}
