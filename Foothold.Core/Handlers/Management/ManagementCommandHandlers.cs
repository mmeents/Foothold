using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Management {

  // How an agent sets up places to work and who works there. What a desk's agents may do stays the owner's: a new role
  // has no tools and a new desk no role, and UpdateItemPropertyCommand refuses to set either. CommandId is an ACmd, or FromApp.

  /// <param name="WorkGroupId">The work group it goes in, or a project folder or folder, to keep it with the project it is for.</param>
  public record AddWorkGroupCommand(int WorkGroupId, string Name, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<ManagementItemDto>;

  /// <param name="DeskRolesId">The folder that holds the roles.</param>
  public record AddDeskRoleCommand(int DeskRolesId, string Name, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<ManagementItemDto>;

  public record AddDeskCommand(int WorkGroupId, string Name, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<ManagementItemDto>;

  /// <param name="TeamId">The team it goes in. The machine's own one is made by the first session.</param>
  public record AddTeamCommand(int TeamId, string Name, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<ManagementItemDto>;

  public record AddTeamMemberCommand(int TeamId, string Name, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<ManagementItemDto>;

  /// <param name="Note">What it still needs before it is of use.</param>
  public record ManagementItemDto(int Id, int ParentId, string Name, string Note);

  public class ManagementCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session)
    : IRequestHandler<AddWorkGroupCommand, ManagementItemDto>, IRequestHandler<AddDeskRoleCommand, ManagementItemDto>,
      IRequestHandler<AddDeskCommand, ManagementItemDto>, IRequestHandler<AddTeamCommand, ManagementItemDto>,
      IRequestHandler<AddTeamMemberCommand, ManagementItemDto> {

    public Task<ManagementItemDto> Handle(AddWorkGroupCommand request, CancellationToken cancellationToken) =>
      Add(request.WorkGroupId, AItemType.WorkGroupModel, AItemType.WorkGroupModel, request.Name, request.CommandId,
        $"Add its desks with {CmdExts.CmdAddDesk}.", cancellationToken);

    public Task<ManagementItemDto> Handle(AddDeskRoleCommand request, CancellationToken cancellationToken) =>
      Add(request.DeskRolesId, AItemType.DeskRolesModel, AItemType.DeskRoleModel, request.Name, request.CommandId,
        $"It has no tools yet. The owner chooses them in the app, in {Cx.ItRoleCommands}.", cancellationToken);

    public Task<ManagementItemDto> Handle(AddDeskCommand request, CancellationToken cancellationToken) =>
      Add(request.WorkGroupId, AItemType.WorkGroupModel, AItemType.DeskModel, request.Name, request.CommandId,
        $"It can't be used until the owner sets its {Cx.ItDeskRole} in the app. For a line it also needs an {Cx.ItOperator}, and {Cx.ItEnabled}.",
        cancellationToken);

    public Task<ManagementItemDto> Handle(AddTeamCommand request, CancellationToken cancellationToken) =>
      Add(request.TeamId, AItemType.TeamModel, AItemType.TeamModel, request.Name, request.CommandId,
        $"Add its members with {CmdExts.CmdAddTeamMember}.", cancellationToken);

    public Task<ManagementItemDto> Handle(AddTeamMemberCommand request, CancellationToken cancellationToken) =>
      Add(request.TeamId, AItemType.TeamModel, AItemType.TeamMemberModel, request.Name, request.CommandId,
        $"Set its {Cx.ItPresence} to a model. After that it can be the {Cx.ItOperator} of a desk.", cancellationToken);

    private async Task<ManagementItemDto> Add(int parentId, AItemType parentType, AItemType type, string? text, int commandId, string note,
        CancellationToken cancellationToken) {

      var name = string.IsNullOrWhiteSpace(text) ? throw new ArgumentException("Give it a name.") : text.AsItemName();
      var parent = await context.LoadParent(parentId, parentType, type, cancellationToken);

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var row = await context.AddItemRow(parent.Id, parent.MachineId, type, name, cancellationToken);
      if (!parent.IsProjectPart()) row.FilePath = ItemPathExt.NewPath(type, row.Name, parent.FilePath);     // in a project, paths are the disk's
      context.AddChange(row.Id, session.SessionId, commandId, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([parent.Id]), cancellationToken);
      return new ManagementItemDto(row.Id, parent.Id, row.Name, note);
    }
  }

  internal static class ManagementExt {

    /// <summary>A project folder or a folder inside one.</summary>
    internal static bool IsProjectPart(this Item item) => (AItemType)item.ItemTypeId is AItemType.ProjectFolderModel or AItemType.RelativeFolderModel;

    /// <summary>What a new item goes under, with its properties. The error says how to find the right one.</summary>
    internal static async Task<Item> LoadParent(this FootholdDb context, int parentId, AItemType parentType, AItemType type,
        CancellationToken cancellationToken) {

      var parent = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == parentId && !i.IsArchived, cancellationToken);
      if (parent?.ItemTypeId == (int)parentType || (type == AItemType.WorkGroupModel && parent?.IsProjectPart() == true)) return parent!;
      var problem = parent == null ? $"Item {parentId} was not found." : $"Item {parentId} is a {(AItemType)parent.ItemTypeId}.";
      throw new InvalidOperationException($"{problem} A {type} goes under a {parentType}. To find those use {CmdExts.CmdSearch} with byType {(int)parentType}.");
    }
  }
}
