using Foothold.Core.Constants;
using Foothold.Core.Models;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using System.Collections.Generic;

namespace Foothold.Core.Extensions {

  public static class AItemTypeExtensions {
    public static int ImageIndex(this AItemType itemType) {
      return itemType switch {
        AItemType.OrganizationModel => 20,
        AItemType.MachineModel => 28,      

        AItemType.GatewaysModel => 13,
        AItemType.PresenceAppUiGatewayModel => 25,
        AItemType.PresModelHumanModel => 19,
        AItemType.PresenceLmStudioGatewayModel => 25,
        AItemType.PresModelLmStudioModel => 19,
        AItemType.PresenceClaudeGatewayModel => 25,
        AItemType.PresModelClaudeModel => 19,
        AItemType.PresenceGrokGatewayModel => 25,
        AItemType.PresModelGrokModel => 19,

        AItemType.CredentialStoreModel => 29,
        AItemType.GitHubCredentialModel => 15,

        AItemType.TeamModel => 19,
        AItemType.TeamMemberModel => 19,

        AItemType.DeskRolesModel => 21,
        AItemType.DeskRoleModel => 17,

        AItemType.WorkGroupModel => 21,
        AItemType.DeskLogModel => 22,
        AItemType.DeskModel => 22,
        AItemType.TodoModel => 23,
        AItemType.TodoAttemptModel => 24,


        AItemType.ProjectFolderModel => 1,
        AItemType.RelativeFolderModel => 1,
        AItemType.RelativeFileModel => 17,

        AItemType.GithubRepoModel => 21,
        AItemType.GithubRepoBranchModel => 13,
        AItemType.GitFolderModel => 1,
        AItemType.GitFileModel => 17,

        _ => -1
      };
    }     

    // list needs to include the group types that have child lookups for the properties combos.
    public static HashSet<AItemType> GetLookupTypes() {
      HashSet<AItemType> lookupTypes = new HashSet<AItemType>(){
          AItemType.ActiveItemTypes,
          AItemType.McpCommands,
          AItemType.TodoStatuses,
          AItemType.RunStatus,          
          AItemType.LinkResolutionTypes,          
          AItemType.DrawStatus,          
          AItemType.SurveyStatus,
          AItemType.QuestionTypes,
          AItemType.SubmissionStatus,
          AItemType.TestSuiteRunStatus
      };
      return lookupTypes;
    }
      

    public static HashSet<AItemType> GetParentFileFolderDependTypes() {
      HashSet<AItemType> fileNodeTypes = new HashSet<AItemType>(){
 //       AItemType.OrganizationModel,  removed because root is different than folder of leaf, no parent dependency.
        AItemType.DeskRolesModel,
        AItemType.CredentialStoreModel,
        AItemType.GitHubCredentialModel,
        AItemType.DeskRoleModel,
        AItemType.TeamModel,
        AItemType.TeamMemberModel,
        AItemType.WorkGroupModel,
        AItemType.DeskLogModel,
        AItemType.DeskModel,        
        AItemType.ProjectFolderModel,
        AItemType.RelativeFolderModel,
        AItemType.GitFolderModel,
        AItemType.GitFileModel        
      };
      return fileNodeTypes;
    }  
    public static bool IsFolderType(this int itemTypeId) {      
      return itemTypeId switch {
        (int)AItemType.OrganizationModel => true,
        (int)AItemType.DeskRolesModel => true,
        (int)AItemType.TeamModel => true,
        (int)AItemType.WorkGroupModel => true,
        (int)AItemType.DeskLogModel => true,        
        (int)AItemType.ProjectFolderModel => true,
        (int)AItemType.RelativeFolderModel => true,
        _ => false
      };
    }

    public static bool IsAParentFolder(this int itemTypeId) {
      return itemTypeId switch {
        //(int)AItemType.OrganizationModel => true,
        (int)AItemType.DeskRolesModel => true,
        (int)AItemType.TeamModel => true,
        (int)AItemType.WorkGroupModel => true,
        (int)AItemType.DeskLogModel => true,        
        (int)AItemType.ProjectFolderModel => true,
        (int)AItemType.RelativeFolderModel => true,        
        _ => false
      };
    }
    

    public static bool IsOnPostPathUpdate(this int itemTypeId) {
      return itemTypeId switch {
        (int)AItemType.OrganizationModel => true,
        (int)AItemType.DeskRolesModel => true,
        (int)AItemType.DeskRoleModel => true,
        (int)AItemType.TeamModel => true,
        (int)AItemType.TeamMemberModel => true,
        (int)AItemType.WorkGroupModel => true,
        (int)AItemType.DeskLogModel => true,
        (int)AItemType.DeskModel => true,        
        (int)AItemType.ProjectFolderModel => true,
        (int)AItemType.RelativeFolderModel => true,
        (int)AItemType.GitFolderModel => true,
        (int)AItemType.GitFileModel => true,        
        _ => false
      };
    }
        
    public static bool IsValidGitFolderParent(this int itemTypeId) {
      return itemTypeId switch {
        (int)AItemType.GitFolderModel => true,
        (int)AItemType.ProjectFolderModel => true,
        (int)AItemType.RelativeFolderModel => true,
        _ => false
      };
    }
         
    public static bool CanDuplicate(this int itemTypeId) {
      return itemTypeId switch {
        (int)AItemType.PresModelClaudeModel => true,
        (int)AItemType.PresModelGrokModel => true,
        (int)AItemType.TeamMemberModel => true,
        (int)AItemType.DeskRoleModel => true,
        (int)AItemType.WorkGroupModel => true,
        (int)AItemType.DeskModel => true,
        (int)AItemType.TodoModel => true,
        
        (int)AItemType.ProjectFolderModel => true,
        (int)AItemType.RelativeFolderModel => true,
        (int)AItemType.GitFolderModel => true,
        (int)AItemType.GitFileModel => true,        
        _ => false
      };

    }

    public static string AsIdString(this AItemType itemType) {
      var itemTypeStr = itemType.ToString().Replace("Model", "").AsLowerCaseFirstLetter()+"Id";      
      return itemTypeStr;
    }

    public static string AsNameString(this ItemDto item) {
      if (item == null || item.ItemType == null) return "";
      AItemType itemType = (AItemType)item.ItemTypeId;
      var itemString = itemType.AsIdString()+": "+item.Id.ToString() + " " + item.Name;
      return itemString;
    }

  }
}
