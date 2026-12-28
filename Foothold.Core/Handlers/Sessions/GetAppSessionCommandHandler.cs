using MediatR;
using Microsoft.EntityFrameworkCore;
using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;

namespace Foothold.Core.Handlers.Sessions {

  public record GetAppSessionCommand(string Provider) : IMcpRequest, IRequest<AppSessionResponse?>;

  public class AppSessionResponse {
    public int OrgId { get; set; } = 0;
    public int MachineId { get; set; } = 0;
    public int SessionId { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }

  public class GetAppSessionCommandHandler : IRequestHandler<GetAppSessionCommand, AppSessionResponse?> {
    private readonly FootholdDb _dbContext;
    private readonly IMediator _mediator;
    private readonly IAppSessionService _session;

    public GetAppSessionCommandHandler(
      FootholdDb dbContext, 
      IMediator mediator, 
      IAppSessionService session
    ) {
      _dbContext = dbContext;
      _mediator = mediator;
      _session = session;
    }

    public async Task<AppSessionResponse?> Handle(GetAppSessionCommand request, CancellationToken cancellationToken) {

      // so app starts up, there should be only 1 Organization root. need to find or add it.      
      // if adding org for the first time add all org folders else
      //   we can create a session record and session response and exit early.
      AppSessionResponse result = new();
      var machineName = Environment.MachineName.ToLower().AsUpperCaseFirstLetter();
      var userName = Environment.UserName;
      var provider = request.Provider;
      var processId = Environment.ProcessId;
      string HarnessAppRootFolder = AppPathExt.CommonAppPath;  // projects, logs and keys are folders beside the ones made here.
      bool machineExisted = true;

      // check add org item.
      var orgRoot = await _dbContext.Items.FirstOrDefaultAsync(i => i.ItemTypeId == (int)AItemType.OrganizationModel, cancellationToken);
      result.OrgId = orgRoot?.Id ?? 0;
      ItemDto? orgItem = null;
      _session.Initialize(userName, 0, 0, 0, provider);
      if (result.OrgId == 0) {        
        orgItem = await _mediator.Send(new CreateItemCommand(null, (int)AItemType.OrganizationModel, 
          Cx.AppName, null, $"{Cx.AppName} - {Cx.AppDescription}"), cancellationToken).ConfigureAwait(false);
        result.OrgId = orgItem?.Id ?? 0;
        if (orgItem == null || result.OrgId == 0) {
          throw new Exception("Failed to create organization root");
        }        
        await _mediator.SetProperty(orgItem, Cx.ItCharter, Cx.OrgCharter).ConfigureAwait(false);
      } else { 
        orgItem = await _dbContext.GetItemDtoById(result.OrgId, cancellationToken).ConfigureAwait(false);        
        if (orgItem == null) { throw new Exception("Failed to get Organization from database."); }
        result.OrgId = orgItem.Id;
      }

      // check add machine item.
      int humanPresenceId = 0;
      var machineModelName = $"{Cx.AppNameLocal}On{machineName}";
      ItemDto? machineItem = null;
      var aMachineChildId = orgItem.Children.FirstOrDefault(i => i.ItemTypeId == (int)AItemType.MachineModel && i.Name == machineModelName)?.Id ?? 0;
      if (aMachineChildId == 0) {
        machineExisted = false;
        machineItem = await _mediator.Send(
          new CreateItemCommand(result.OrgId, (int)AItemType.MachineModel, machineModelName, HarnessAppRootFolder, $"{Cx.AppNameLocal}"), cancellationToken).ConfigureAwait(false);        
        if (machineItem == null) {
          throw new Exception("Failed to create harness item");
        }        
        result.MachineId = machineItem.Id;        
        await _mediator.SetProperty(machineItem, Cx.ItMachineName, machineName).ConfigureAwait(false);        

        var gatewayPath = Path.Combine(HarnessAppRootFolder, Cx.AppGatewayFolder);
        var gatewayItem = await _mediator.Send(
          new CreateItemCommand(machineItem.Id, (int)AItemType.GatewaysModel,
            Cx.AppGatewayFolder, gatewayPath, $"{Cx.AppGatewayFolder}", machineItem.Id), cancellationToken).ConfigureAwait(false);

        if (gatewayItem != null) {
          var aooGatewayPath = Path.Combine(gatewayPath, Cx.AppPresenceFolder);
          var aooGatewayItem = await _mediator.Send(
            new CreateItemCommand(gatewayItem.Id, (int)AItemType.PresenceAppUiGatewayModel,
              Cx.AppPresenceFolder, aooGatewayPath, $"{Cx.AppPresenceFolder}", machineItem.Id), cancellationToken).ConfigureAwait(false);
          if (aooGatewayItem != null) {            
            var aoPresPath = Path.Combine(aooGatewayPath, $"{userName}.json");
            var aoPresItem = await _mediator.Send(
              new CreateItemCommand(aooGatewayItem.Id, (int)AItemType.PresModelHumanModel, userName, aoPresPath, $"{userName}", machineItem.Id), cancellationToken).ConfigureAwait(false);           
            if (aoPresItem != null) {
              humanPresenceId = aoPresItem.Id;
            }
          }
        }

      } else {
        result.MachineId = aMachineChildId;        
        machineItem = await _dbContext.GetItemDtoById(result.MachineId, cancellationToken).ConfigureAwait(false);
        if (machineItem == null) { throw new Exception("Failed to get the machine item"); }        
      }

      // work out the session id for the user.
      var session = await _dbContext.Find(machineName, provider, userName).ConfigureAwait(false);
      if (session != null) {
        result.SessionId = session.Id;        
      } else {
        var session2 = await _dbContext.AddSession(machineName, provider, userName, result.MachineId, processId).ConfigureAwait(false);
        if (session2 == null) {
          throw new Exception("Failed to create session");
        }
        result.SessionId = session2.Id;
      }
      _session.Initialize(userName, result.OrgId, result.MachineId, result.SessionId, provider);  // final initialize

      // if box existed then just exist after solving for session.  
      if (machineExisted) { return result; }

      // if not it's the first time through so build out the rest of the org and machine folders and items.
      // CredentialStore folder on machine
      var CredentialStoreRelation = machineItem.Children.FirstOrDefault(c => c.ItemTypeId == (int)AItemType.CredentialStoreModel);
      if (CredentialStoreRelation == null) { 
        var CredentialStorePath = Path.Combine(HarnessAppRootFolder, Cx.AppCredentialStoreFolder);
        ItemDto? itemDto = await _mediator.Send(
          new CreateItemCommand(machineItem.Id, 
            (int)AItemType.CredentialStoreModel, Cx.AppCredentialStoreFolder, CredentialStorePath, "", machineItem.Id), cancellationToken).ConfigureAwait(false);
      }

      // digital Operators on org
      int humanOperatorId = 0;
      var DigitalOperatorPoolRelation = machineItem.Children.FirstOrDefault(c => c.ItemTypeId == (int)AItemType.TeamModel);
      if (DigitalOperatorPoolRelation == null) {
        var teamPath = Path.Combine(HarnessAppRootFolder, Cx.AppTeamFolder);
        ItemDto? DoPoolDto = await _mediator.Send(
          new CreateItemCommand(machineItem.Id, (int)AItemType.TeamModel, Cx.AppTeamFolder, teamPath, "", machineItem.Id), cancellationToken).ConfigureAwait(false);
        if (DoPoolDto != null) {

          // add a digital operator model for the current user.
          var name = userName;
          var humanPresPath = Path.Combine(teamPath, name.UrlSafe() + ".json");
          var newItem = await _mediator.Send(
            new CreateItemCommand(DoPoolDto.Id, (int)AItemType.TeamMemberModel, name, humanPresPath, "", machineItem.Id), cancellationToken).ConfigureAwait(false);
          if (newItem != null) {
            humanOperatorId = newItem.Id;
            
            var itPresenceProp = newItem.Properties.FirstOrDefault(p => p.Name == Cx.ItPresence);
            if (itPresenceProp != null) {
              
              itPresenceProp.Value = humanPresenceId.ToString();              
              await itPresenceProp.SaveProp(newItem, _mediator);
                                   
            }
          }
        }
      }

      // Desk Roles folder
      var DeskRolesRelation = machineItem.Children.FirstOrDefault(c => c.ItemTypeId == (int)AItemType.DeskRolesModel);
      if (DeskRolesRelation == null) {
        var deskRolesPath = Path.Combine(HarnessAppRootFolder, Cx.AppDeskRolesFolder);
        ItemDto? DeskRoles = await _mediator.Send(
          new CreateItemCommand(machineItem.Id, (int)AItemType.DeskRolesModel, Cx.AppDeskRolesFolder, deskRolesPath, "", machineItem.Id), cancellationToken).ConfigureAwait(false);
      }

      // Work Group folder
      var WorkGroupChildItem = machineItem.Children.FirstOrDefault(c => c.ItemTypeId == (int)AItemType.WorkGroupModel);
      ItemDto? WorkGroup = null;
      string workGroupPath = Path.Combine(HarnessAppRootFolder, Cx.AppWorkGroupFolder);
      if (WorkGroupChildItem == null) {        
        WorkGroup = await _mediator.Send(
          new CreateItemCommand(machineItem.Id, (int)AItemType.WorkGroupModel, Cx.AppWorkGroupFolder, workGroupPath, "", machineItem.Id), cancellationToken).ConfigureAwait(false);
        if (WorkGroup == null) {
          throw new Exception("Failed to create work group folder");
        }        
      } else { 
        WorkGroup = await _dbContext.GetItemDtoById(WorkGroupChildItem.Id).ConfigureAwait(false);     
      }
      if (WorkGroup != null) {
        var appSyncDeskName = $"StopOn{machineName}";
        var appSyncDeskId = WorkGroup.Children.FirstOrDefault(c => c.ItemTypeId == (int)AItemType.DeskLogModel && c.Name == appSyncDeskName)?.Id ?? 0;
        if (appSyncDeskId == 0) {
          var syncDeskPath = Path.Combine(workGroupPath, appSyncDeskName);
          ItemDto? defaultLogDesk = await _mediator.Send(  // add default system stopping desk.
            new CreateItemCommand(WorkGroup.Id, (int)AItemType.DeskLogModel, appSyncDeskName, syncDeskPath, "", machineItem.Id), cancellationToken).ConfigureAwait(false);

          if (defaultLogDesk != null) {
            await _mediator.SetProperty(defaultLogDesk, Cx.ItOperator, humanOperatorId.ToString()).ConfigureAwait(false);
          }
        }
      }

      // projects folder. The only one that gets scanned, so logs and keys stay outside the tree.
      var projectsPath = AppPathExt.AppProjectsPath;
      var projectsName = Path.GetFileName(projectsPath);
      var DocsRelation = machineItem.Children.FirstOrDefault(c => c.ItemTypeId == (int)AItemType.ProjectFolderModel && c.Name == projectsName);
      if (DocsRelation == null) {
        ItemDto? DocsItem = await _mediator.Send(
          new CreateItemCommand(machineItem.Id, (int)AItemType.ProjectFolderModel, projectsName, projectsPath, null, machineItem.Id), cancellationToken).ConfigureAwait(false);
      }

      return result;
      
    }

  }
}
