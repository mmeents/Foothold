using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Testing {

  /// <summary>
  /// Adds a test suite to a project folder or a folder inside one. Its FilePath is the project or solution that is
  /// tested. For the app's menu only. Not in ACmd: a suite says what gets run on this machine, so the owner adds it.
  /// </summary>
  public record AddTestSuiteCommand(int FolderId, string ProjectPath) : IMcpRequest, IRequest<ItemDto>;

  public class AddTestSuiteCommandHandler(FootholdDb context, IMediator mediator, IAppSessionService session)
    : IRequestHandler<AddTestSuiteCommand, ItemDto> {

    public static readonly string[] Extensions = [".csproj", ".sln", ".slnx"];

    public async Task<ItemDto> Handle(AddTestSuiteCommand request, CancellationToken cancellationToken) {
      var folder = await context.Items.AsNoTracking()
        .FirstOrDefaultAsync(i => i.Id == request.FolderId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.FolderId} was not found.");
      if ((AItemType)folder.ItemTypeId is not (AItemType.ProjectFolderModel or AItemType.RelativeFolderModel))
        throw new InvalidOperationException("A test suite goes in a project folder or a folder inside one.");
      if (folder.MachineId != session.MachineId) throw new InvalidOperationException($"{folder.Name} is not on this machine.");

      if (!Path.IsPathFullyQualified(request.ProjectPath)) throw new ArgumentException("The project needs a full path.");
      var path = Path.GetFullPath(request.ProjectPath);
      if (!Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
        throw new ArgumentException($"A test suite runs one of these: {string.Join(", ", Extensions)}.");
      if (!File.Exists(path)) throw new FileNotFoundException($"{path} does not exist.");

      var name = Path.GetFileNameWithoutExtension(path);
      var suite = await mediator.Send(new CreateItemCommand(folder.Id, (int)AItemType.TestSuiteModel, name, path, null, folder.MachineId), cancellationToken)
        ?? throw new InvalidOperationException($"{name} could not be added.");
      context.AddChange(suite.Id, session.SessionId, ChangeLogExt.FromApp, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await mediator.Publish(new ItemsChangedNotification([folder.Id]), cancellationToken);
      return suite;
    }
  }
}
