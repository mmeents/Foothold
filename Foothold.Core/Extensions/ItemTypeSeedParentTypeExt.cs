using Foothold.Core.Enums;

namespace Foothold.Core.Extensions {
  public static class ItemTypeSeedParentTypeExt {

    public static AItemType? ParentType(this AItemType itemType) {
      return itemType switch {

        AItemType.NotSet => null,
        AItemType.ActiveItemTypes => null,
        AItemType.McpCommands => null,

        AItemType.TodoStatuses => null,
        AItemType.TodoNotStarted => AItemType.TodoStatuses,
        AItemType.TodoInProgress => AItemType.TodoStatuses,
        AItemType.TodoCompleteForward => AItemType.TodoStatuses,
        AItemType.TodoAbortedPushBack => AItemType.TodoStatuses,
        AItemType.TodoFailedForward => AItemType.TodoStatuses,

        AItemType.RunStatus => null,
        AItemType.RunInProgress => AItemType.RunStatus,
        AItemType.RunCompleted => AItemType.RunStatus,
        AItemType.RunFailed => AItemType.RunStatus,
        AItemType.RanWithoutClose => AItemType.RunStatus,                

        AItemType.LinkResolutionTypes => null,
        AItemType.LinkNotResolved => AItemType.LinkResolutionTypes,
        AItemType.LinkResolved => AItemType.LinkResolutionTypes,        

        AItemType.DrawStatus => null,
        AItemType.DrawIssued => AItemType.DrawStatus,
        AItemType.DrawDeclined => AItemType.DrawStatus,
        AItemType.DrawWritten => AItemType.DrawStatus,
        AItemType.DrawAccepted => AItemType.DrawStatus,
        AItemType.DrawRejected => AItemType.DrawStatus,        

        AItemType.SurveyStatus => null,
        AItemType.SurveyDraftState => AItemType.SurveyStatus,
        AItemType.SurveyOpenState => AItemType.SurveyStatus,
        AItemType.SurveyClosedState => AItemType.SurveyStatus,

        AItemType.QuestionTypes => null,
        AItemType.QuestionSingleChoice => AItemType.QuestionTypes,        
        AItemType.QuestionOpenEnded => AItemType.QuestionTypes,

        AItemType.SubmissionStatus => null,
        AItemType.SubmissionInProgress => AItemType.SubmissionStatus,
        AItemType.SubmissionCompleted => AItemType.SubmissionStatus,
        AItemType.SubmissionInvalid => AItemType.SubmissionStatus,
        AItemType.SubmissionAbandoned => AItemType.SubmissionStatus,

        AItemType.TestSuiteRunStatus => null,
        AItemType.TestSuiteInProgress => AItemType.TestSuiteRunStatus,
        AItemType.TestSuitePassed => AItemType.TestSuiteRunStatus,
        AItemType.TestSuiteFailed => AItemType.TestSuiteRunStatus,
        AItemType.TestSuiteBuildFailed => AItemType.TestSuiteRunStatus,
        AItemType.TestSuiteTimeOut => AItemType.TestSuiteRunStatus,


        AItemType.OrganizationModel => (AItemType?)null, // A virtual decentralized organization app context. created at startup if it does not exist. 

        AItemType.TeamModel => AItemType.MachineModel,
        AItemType.TeamMemberModel => AItemType.TeamModel,

        AItemType.DeskRolesModel => AItemType.MachineModel,
        AItemType.DeskRoleModel => AItemType.DeskRolesModel,

        AItemType.MachineModel => AItemType.OrganizationModel,   // A processor core model for the organization. A model of the pc the loom app is running on. 
       
        AItemType.GatewaysModel => AItemType.MachineModel,

        AItemType.PresenceAppUiGatewayModel => AItemType.GatewaysModel,
        AItemType.PresModelHumanModel => AItemType.PresenceAppUiGatewayModel,

        AItemType.PresenceLmStudioGatewayModel => AItemType.GatewaysModel,    // LM Studio instance details for 1 model. this or next, to be used as base for the DigitalOperatorModel.
        AItemType.PresModelLmStudioModel => AItemType.PresenceLmStudioGatewayModel,     // Claude instance details for 1 model.

        AItemType.PresenceClaudeGatewayModel => AItemType.GatewaysModel,   // Claude instance details for 1 Harness.
        AItemType.PresModelClaudeModel => AItemType.PresenceClaudeGatewayModel,     // Claude instance details for 1 model. 

        AItemType.PresenceGrokGatewayModel => AItemType.GatewaysModel,   // Grok instance details for 1 Harness.
        AItemType.PresModelGrokModel => AItemType.PresenceGrokGatewayModel,     // Grok instance details for 1 model. 

        AItemType.CredentialStoreModel => AItemType.MachineModel,
        AItemType.GitHubCredentialModel => AItemType.CredentialStoreModel,

        AItemType.WorkGroupModel => AItemType.MachineModel,
        AItemType.DeskLogModel => AItemType.WorkGroupModel,
        AItemType.DeskModel => AItemType.WorkGroupModel,
        AItemType.TodoModel => AItemType.DeskModel,
        AItemType.TodoAttemptModel => AItemType.TodoModel,

        AItemType.ProjectFolderModel => AItemType.MachineModel,
        AItemType.RelativeFolderModel => AItemType.ProjectFolderModel,
        AItemType.RelativeFileModel => AItemType.RelativeFolderModel,

        AItemType.TestSuiteModel => AItemType.RelativeFolderModel,
        AItemType.TestResultModel => AItemType.TestSuiteModel,

        AItemType.GithubRepoModel => AItemType.RelativeFolderModel,
        AItemType.GithubRepoBranchModel => AItemType.GithubRepoModel,
        AItemType.GitFolderModel => AItemType.RelativeFolderModel,
        AItemType.GitFileModel => AItemType.GitFolderModel,

        AItemType.SurveyModel => AItemType.RelativeFolderModel,
        AItemType.QuestionModel => AItemType.SurveyModel,
        AItemType.OptionModel => AItemType.QuestionModel,
        AItemType.SubmissionModel => AItemType.SurveyModel,
        AItemType.ResponseModel => AItemType.SubmissionModel,

        AItemType.PatternModel => AItemType.RelativeFolderModel,
        AItemType.PatternDimensionModel => AItemType.PatternModel,
        AItemType.PatternOptionModel => AItemType.PatternDimensionModel,
        AItemType.PatternDrawModel => AItemType.PatternModel,
        AItemType.PdfModel => AItemType.RelativeFileModel,
        AItemType.PdfPageModel => AItemType.PdfModel,

        _ => itemType
      };
    }


  }
}
