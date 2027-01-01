using System;


namespace Foothold.Core.Enums {
  public enum AItemType {    

    NotSet = 1, // dynamic lookup types need a default value.
    ActiveItemTypes = 2,  // a virtual type for getting all active item types in the system. used for lookups.
    McpCommands = 10,

    TodoStatuses = 20,
      TodoNotStarted = 21,
      TodoInProgress = 22,
      TodoCompleteForward = 23,
      TodoAbortedPushBack = 24,
      TodoFailedForward = 25,

    RunStatus = 30,
      RunInProgress = 31,
      RunCompleted = 32,
      RunFailed = 33,
      RanWithoutClose = 34,

    LinkResolutionTypes = 40,
      LinkNotResolved = 41,
      LinkResolved = 42,

    DrawStatus = 50,
      DrawIssued = 51,
      DrawDeclined = 52,
      DrawWritten = 53,
      DrawAccepted = 54,
      DrawRejected = 55,    

    SurveyStatus = 60,
      SurveyDraftState = 61,
      SurveyOpenState = 62,
      SurveyClosedState = 63,

    QuestionTypes = 70,
      QuestionSingleChoice = 71,      
      QuestionOpenEnded = 73,

    SubmissionStatus = 80,
      SubmissionInProgress = 81,
      SubmissionCompleted = 82,
      SubmissionInvalid = 83,
      SubmissionAbandoned = 84,

    TestSuiteRunStatus = 90,      
      TestSuiteInProgress = 91,
      TestSuitePassed = 92,
      TestSuiteFailed = 93,
      TestSuiteBuildFailed = 94,
      TestSuiteTimeOut = 95,



    // below are the main tree view nodes for the app. 
    OrganizationModel = 1000, // A virtual decentralized organization app context. created at startup if it does not exist. 

    TeamModel = 1010, // folder or pool 
    TeamMemberModel = 1015, //(Id, name, Presence, Rating)  // digital worker.
                            //
    DeskRolesModel = 1020,   // folder for org roles like doc writer, researcher, reviewer.
    DeskRoleModel = 1025,    // (Id, name, description)  // role details.

    MachineModel = 1030,   // A processor core model for the organization. A model of the pc the app is running on.        

        GatewaysModel = 1100,  // folder for gateways of the harness.
          PresenceAppUiGatewayModel = 1110,  // The app gateway is representing App As the Gateway for Human operators to be named.  
            PresModelHumanModel = 1115,  // The app gateway is representing App As the Gateway for Human operators to be named.

          PresenceLmStudioGatewayModel = 1120,   // LM Studio instance details. enough to query the models.
            PresModelLmStudioModel = 1125,     // LmStudio model for each model found.

          PresenceClaudeGatewayModel = 1130,   // Claude instance details. enough to query the models.
            PresModelClaudeModel = 1135,     // Claude model for each model found.

          PresenceGrokGatewayModel = 1140,   // Grok instance details. enough to query the models.
            PresModelGrokModel = 1145,     // Grok model for each model found.


        CredentialStoreModel = 1200, // folder for credentials of the organization.
          GitHubCredentialModel = 1201,    // credential details.

      WorkGroupModel = 1240,     // automation central.
        DeskLogModel = 1243,    // default type of desk as default for desk flow chaining
        DeskModel = 1245,       // The regeular desk model
          TodoModel = 1250,     // desk has a stack of todos to complete its work.
            TodoAttemptModel = 1255,  // work attempts add as attempts.
   

      ProjectFolderModel = 1300,

      RelativeFolderModel = 1310,  // a regulear project folder
      RelativeFileModel = 1315,

      TestSuiteModel = 1340,  // a test suite is a collection of tests that can be run together.
      TestResultModel = 1345,  // a test result is a record of the outcome of a test run.

      GithubRepoModel = 1400,
      GithubRepoBranchModel = 1405,
      GitFolderModel = 1410,
      GitFileModel = 1415,

      SurveyModel = 1500,
        QuestionModel = 1501,
          OptionModel = 1503,
        SubmissionModel = 1505,
          ResponseModel = 1507,

      PatternModel = 1520,
        PatternDimensionModel = 1521,
          PatternOptionModel = 1523,
        PatternDrawModel = 1525,

      PdfModel = 1600,       // what was read from a pdf, under the file. Filled by apps that parse them, such as Kindling.
        PdfPageModel = 1601, // one page, its text as markdown in Content. 1602 is kept for sections.

  }
}
