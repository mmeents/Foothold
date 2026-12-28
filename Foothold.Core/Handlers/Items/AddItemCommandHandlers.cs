using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;

namespace Foothold.Core.Handlers.Items {

  /// <summary>Makes a new file. Never overwrites one.</summary>
  /// <param name="ParentId">A project folder or a folder inside one.</param>
  /// <param name="Text">May be empty: MCPSharp can't tell that from forgotten, so the result says the file is empty.</param>
  public record AddFileCommand(int ParentId, string? Name, string? Text) : IMcpRequest, IRequest<AddedItemDto>;

  /// <summary>Makes a new folder.</summary>
  public record AddFolderCommand(int ParentId, string? Name) : IMcpRequest, IRequest<AddedItemDto>;

  public class AddFileCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<AddFileCommand, AddedItemDto> {
    public Task<AddedItemDto> Handle(AddFileCommand request, CancellationToken cancellationToken) =>
      context.AddOnDisk(request.ParentId, session, ACmd.CmdAddFile, request.Name, request.Text ?? "", cancellationToken);
  }

  public class AddFolderCommandHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<AddFolderCommand, AddedItemDto> {
    public Task<AddedItemDto> Handle(AddFolderCommand request, CancellationToken cancellationToken) =>
      context.AddOnDisk(request.ParentId, session, ACmd.CmdAddFolder, request.Name, null, cancellationToken);
  }
}
