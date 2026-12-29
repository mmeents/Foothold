using MediatR;
using Microsoft.SqlServer.Server;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;

namespace Foothold.Core.Handlers.Documentation {

  public record HelpQuery(string? Command) : IMcpRequest, IRequest<string>;

  public class HelpQueryHandler : IRequestHandler<HelpQuery, string> {
    private readonly IAppSessionService _session;
    public HelpQueryHandler(IAppSessionService session) {
      _session = session;
    }
    public async Task<string> Handle(HelpQuery request, CancellationToken cancellationToken) {
      var orgId = _session.OrganizationId;
      var machineId = _session.MachineId;
      var provider = _session.Provider;
      var nameOnSession = _session.NameOnSession;

      var sb = new StringBuilder();
      sb.AppendLine($"{Cx.AppName}Mcp v{Cx.AppVersion} Operators Guide: all times should be utc, now is {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z ");            
      sb.AppendLine($"See you as {provider} operating for {nameOnSession}.");      
      sb.AppendLine($"Folder tree starts with item Id: {orgId} of typeId {AItemType.OrganizationModel.AsIntString()} {AItemType.OrganizationModel}.");
      sb.AppendLine($"Child to the Org is the Machine your on MachineId: {machineId} of typeId {AItemType.MachineModel.AsIntString()} {AItemType.MachineModel}.");
      sb.AppendLine($"Machine Folders have main folders with types:");      
      sb.AppendLine($"  {AItemType.DeskRolesModel.AsIntString()} {AItemType.DeskRolesModel} is a folder for Desk Roles used to assign commands to roles for a Desk.");
      sb.AppendLine($"  {AItemType.TeamModel.AsIntString()} {AItemType.TeamModel} is a special folder holding Operators used in desk assignment.");
      sb.AppendLine($"  {AItemType.WorkGroupModel.AsIntString()} {AItemType.WorkGroupModel} is a folder for the desks of the organization.");
      sb.AppendLine($"  {AItemType.ProjectFolderModel.AsIntString()} {AItemType.ProjectFolderModel} is a root watched folder living on a machine.");
      sb.AppendLine($"App has 3 gateway models atm. ({AItemType.PresenceAppUiGatewayModel}, {AItemType.PresenceLmStudioGatewayModel}, {AItemType.PresenceClaudeGatewayModel}).");      
      //sb.AppendLine($"Use {Cx.CmdUpdateItemName} to change an item's name and the changes will ripple through related items.");
      //sb.AppendLine($"The only way to update an Item's Property is to find the property id and use it with the {Cx.CmdUpdateItemProperty} command.");
      //sb.AppendLine($"Use {Cx.CmdAppendItemContent} to append content to an existing item. Valid types are Md document types: OrgDocModel and FileMdModel. Recommend double pound header followed by md section.");
      //sb.AppendLine($"Use {Cx.CmdSearch} or {Cx.CmdGetSummaryById} to search for Items by name or Id. nodesUp means include children; includeProps includes each item's list of properties.");
      //sb.AppendLine($"Use {Cx.CmdGetTypeDetails} <TypeId> to get details about a specific type. 0 to get the categories.");
      //sb.AppendLine($"If you pass a TypeId >= ProjectFolderModel {AItemType.ProjectFolderModel.AsIntString()}, you will get a list of Items that match that type.");
      sb.AppendLine($"Work starts with {CmdExts.CmdCheckIn} and the id of the todo you were given. That unlocks the tools for it. End by closing it, once: {CmdExts.CmdCompleteTodo} when it is done or {CmdExts.CmdRejectTodo} when it can't be, " +
        $"and for a review {CmdExts.CmdReviewPass} or {CmdExts.CmdReviewFail}.");
      sb.AppendLine($"Piece of cake, you got this, let go...");
      return sb.ToString();
    }
  }
}
