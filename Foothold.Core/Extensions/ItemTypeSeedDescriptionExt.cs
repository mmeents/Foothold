using Foothold.Core.Enums;

namespace Foothold.Core.Extensions {
  public static class ItemTypeSeedDescriptionExt {
    public static string Description(this AItemType itemType) {
      return itemType switch {

        // fun stuff, below are the descriptions for the main type enum.
        // 2 sets in one, top half are lookups in groups
        // Bottom < 1000 They represent the main tree view types of nodes.
        AItemType.NotSet => "(none)",
        AItemType.ActiveItemTypes => "Active Item Types ",
        AItemType.McpCommands => "MCP Commands",


        AItemType.TodoStatuses => "Todo Statuses",
        AItemType.TodoNotStarted => "Not Started",
        AItemType.TodoInProgress => "In Progress",
        AItemType.TodoCompleteForward => "Complete Forward",
        AItemType.TodoAbortedPushBack => "Aborted Push Back",
        AItemType.TodoFailedForward => "Failed Forward",

        AItemType.RunStatus => "Run Status",
        AItemType.RunInProgress => "In Progress",
        AItemType.RunCompleted => "Completed",
        AItemType.RunFailed => "Failed",
        AItemType.RanWithoutClose => "Ran Without Close",
        
        AItemType.LinkResolutionTypes => "Link Resolution Types",
        AItemType.LinkNotResolved => "Not Resolved",
        AItemType.LinkResolved => "Resolved",
        
        AItemType.DrawStatus => "Draw Status",
        AItemType.DrawIssued => "Draw Issued",
        AItemType.DrawDeclined => "Draw Declined",
        AItemType.DrawWritten => "Draw Written",
        AItemType.DrawAccepted => "Draw Accepted",
        AItemType.DrawRejected => "Draw Rejected",
                
        AItemType.SurveyStatus => "Survey Status",
        AItemType.SurveyDraftState => "Draft State",
        AItemType.SurveyOpenState => "Open State",
        AItemType.SurveyClosedState => "Closed State",

        AItemType.QuestionTypes => "Question Types",
        AItemType.QuestionSingleChoice => "Single Choice",
        AItemType.QuestionOpenEnded => "Open Ended",

        AItemType.SubmissionStatus => "Submission Status",
        AItemType.SubmissionInProgress => "In Progress",
        AItemType.SubmissionCompleted => "Completed",
        AItemType.SubmissionInvalid => "Invalid",
        AItemType.SubmissionAbandoned => "Abandoned",

        AItemType.TestSuiteRunStatus => "Testing Statuses",
        AItemType.TestSuiteInProgress => "Test Suite In Progress",
        AItemType.TestSuitePassed => "Test Suite Passed",
        AItemType.TestSuiteFailed => "Test Suite Failed",
        AItemType.TestSuiteBuildFailed => "Test Suite Build Failed",
        AItemType.TestSuiteTimeOut => "Test Suite Time Out",

        // below are the main tree view node types for the app.
        AItemType.OrganizationModel => "Organization",  

        AItemType.TeamModel => "Folder of Team Members",
        AItemType.TeamMemberModel => "A Member that sits at a Desk.",

        AItemType.DeskRolesModel => "Folder of Roles for a Desk",
        AItemType.DeskRoleModel => "Role for a Desk",

        AItemType.MachineModel => "The machine representing the apps run on.",

        AItemType.GatewaysModel => "Folder of Gateways Interfaces, the machine sink.",

        AItemType.PresenceAppUiGatewayModel => "App UI Gateway Interface Plug-In",
        AItemType.PresModelHumanModel => "App UI User from machines perspective.",

        AItemType.PresenceLmStudioGatewayModel => "Lm Studio Gateway Interface Plug-In",
        AItemType.PresModelLmStudioModel => "Lm Studio Model as detected from the gateway.",

        AItemType.PresenceClaudeGatewayModel => "Claude Gateway Interface Plug-In",
        AItemType.PresModelClaudeModel => "Claude Model as Manual dup and update.",

        AItemType.PresenceGrokGatewayModel => "Grok Gateway Interface Plug-In",
        AItemType.PresModelGrokModel => "Grok Model as detected from the gateway.",

        AItemType.CredentialStoreModel => "Folder to hold Credentials",
        AItemType.GitHubCredentialModel => "GitHub Credential supporting PAT tokens for the GitHub API access",

        AItemType.WorkGroupModel => "Folder of desks.",
        AItemType.DeskLogModel => "Special Human operated, Stopping Desk",
        AItemType.DeskModel => "Agents Desk provides system prompt and tool suggestions, becomes an operation when it contains a ready Todo child",
        AItemType.TodoModel => "Has ready status, Provides the user prompt and reference to lookup. It becomes the Id of the operator and required to sign their work.",
        AItemType.TodoAttemptModel => "Recorded outcome of the Todo attempt from the agent and desk.",        

        AItemType.ProjectFolderModel => "Project Folder on a machine with change tracking.",        

        AItemType.RelativeFolderModel => "Relative Folder within a Project Folder",
        AItemType.RelativeFileModel => "Relative File within a Relative Folder",

        AItemType.TestSuiteModel => "A test suite is a collection of tests that can be run together.",
        AItemType.TestResultModel => "The result of a test suite execution.",

        AItemType.GithubRepoModel => "GitHub Repo holds details to a GitHub repository",        
        AItemType.GithubRepoBranchModel => "GitHub Repo Branch are the branches available.",

        AItemType.GitFolderModel => "A Git changed tracked folder",
        AItemType.GitFileModel => "a Git change tracked file",

        AItemType.SurveyModel => "Survey Model",
        AItemType.QuestionModel => "Question Model",
        AItemType.OptionModel => "Option Model",
        AItemType.SubmissionModel => "Submission Model",
        AItemType.ResponseModel => "Response Model",

        AItemType.PatternModel => "Pattern Model",
        AItemType.PatternDimensionModel => "Pattern Dimension Model",
        AItemType.PatternOptionModel => "Pattern Option Model",
        AItemType.PatternDrawModel => "Pattern Draw Model",
        AItemType.PdfModel => "Pdf holds the details of a parsed pdf file, and its pages",
        AItemType.PdfPageModel => "Pdf Page holds the text of one page as markdown",

        _ => itemType.ToString()
      };
    }

    


  }
}
