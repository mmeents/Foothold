using System;
using Foothold.Core.Enums;

namespace Foothold.Core.Extensions {
  public static class ItemTypeSeedDefaultRankExt {
    public static int DefaultRank(this AItemType itemType) {
      return itemType switch {

        AItemType.NotSet => 1,
        AItemType.ActiveItemTypes => 1,
        AItemType.McpCommands => 1,

        AItemType.TodoStatuses => 12,
        AItemType.TodoNotStarted => 1,
        AItemType.TodoInProgress => 2,
        AItemType.TodoCompleteForward => 3,
        AItemType.TodoAbortedPushBack => 4,
        AItemType.TodoFailedForward => 5,

        AItemType.RunStatus => 13,
        AItemType.RunInProgress => 1,
        AItemType.RunCompleted => 2,
        AItemType.RunFailed => 3,
        AItemType.RanWithoutClose => 4,

       
        AItemType.LinkResolutionTypes => 15,
        AItemType.LinkNotResolved => 1,
        AItemType.LinkResolved => 2,
                

        AItemType.DrawStatus => 21,
        AItemType.DrawIssued => 1,
        AItemType.DrawDeclined => 2,
        AItemType.DrawWritten => 3,
        AItemType.DrawAccepted => 4,
        AItemType.DrawRejected => 5,
                

        AItemType.SurveyStatus => 25,
        AItemType.SurveyDraftState => 1,
        AItemType.SurveyOpenState => 2,
        AItemType.SurveyClosedState => 3,

        AItemType.QuestionTypes => 26,
        AItemType.QuestionSingleChoice => 1,       
        AItemType.QuestionOpenEnded => 3,

        AItemType.SubmissionStatus => 27,
        AItemType.SubmissionInProgress => 1,
        AItemType.SubmissionCompleted => 2,
        AItemType.SubmissionInvalid => 3,
        AItemType.SubmissionAbandoned => 4,

        AItemType.TestSuiteRunStatus => 27,
        AItemType.TestSuiteInProgress => 1,
        AItemType.TestSuitePassed => 2,
        AItemType.TestSuiteFailed => 3,
        AItemType.TestSuiteBuildFailed => 4,
        AItemType.TestSuiteTimeOut => 5,

        AItemType.OrganizationModel => (int)AItemType.OrganizationModel, // A virtual decentralized organization app context. created at startup if it does not exist. 
        AItemType.TeamModel => (int)AItemType.TeamModel,
        AItemType.TeamMemberModel => (int)AItemType.TeamMemberModel,

        AItemType.DeskRolesModel => (int)AItemType.DeskRolesModel,
        AItemType.DeskRoleModel => (int)AItemType.DeskRoleModel,

        AItemType.MachineModel => (int)AItemType.MachineModel,
        AItemType.GatewaysModel => (int)AItemType.GatewaysModel,
        AItemType.PresenceAppUiGatewayModel => (int)AItemType.PresenceAppUiGatewayModel,
        AItemType.PresModelHumanModel => (int)AItemType.PresModelHumanModel,
        AItemType.PresenceLmStudioGatewayModel => (int)AItemType.PresenceLmStudioGatewayModel,
        AItemType.PresModelLmStudioModel => (int)AItemType.PresModelLmStudioModel,
        AItemType.PresenceClaudeGatewayModel => (int)AItemType.PresenceClaudeGatewayModel,
        AItemType.PresModelClaudeModel => (int)AItemType.PresModelClaudeModel,
        AItemType.PresenceGrokGatewayModel => (int)AItemType.PresenceGrokGatewayModel,
        AItemType.PresModelGrokModel => (int)AItemType.PresModelGrokModel,

        AItemType.CredentialStoreModel => (int)AItemType.CredentialStoreModel,
        AItemType.GitHubCredentialModel => (int)AItemType.GitHubCredentialModel,



        AItemType.WorkGroupModel => (int)AItemType.WorkGroupModel,
        AItemType.DeskLogModel => (int)AItemType.DeskLogModel,
        AItemType.DeskModel => (int)AItemType.DeskModel,
        AItemType.TodoModel => (int)AItemType.TodoModel,
        AItemType.TodoAttemptModel => (int)AItemType.TodoAttemptModel,
        
        
        AItemType.ProjectFolderModel => (int)AItemType.ProjectFolderModel,
        
        AItemType.RelativeFolderModel => (int)AItemType.RelativeFolderModel,
        AItemType.RelativeFileModel => (int)AItemType.RelativeFileModel,

        AItemType.TestSuiteModel => 1340, 
        AItemType.TestResultModel => 1345,

        AItemType.GithubRepoModel => (int)AItemType.GithubRepoModel,
        AItemType.GithubRepoBranchModel => (int)AItemType.GithubRepoBranchModel,

        AItemType.GitFolderModel => (int)AItemType.GitFolderModel,
        AItemType.GitFileModel => (int)AItemType.GitFileModel,

        AItemType.SurveyModel => 1500,
        AItemType.QuestionModel => 1501,
        AItemType.OptionModel => 1503,
        AItemType.SubmissionModel => 1505,
        AItemType.ResponseModel => 1507,

        AItemType.PatternModel => 1520,
        AItemType.PatternDimensionModel => 1521,
        AItemType.PatternOptionModel => 1523,
        AItemType.PatternDrawModel => 1525,
        AItemType.PdfModel => 1600,
        AItemType.PdfPageModel => 1601,
        _ => 0
      };
    }
  }
}
