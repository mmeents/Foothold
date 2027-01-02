namespace Foothold.Core.Constants {

  // This class contains constants and configuration values for the Foothold applications.
  public static class Cx {    

    // The Org details.
    public static string AppName => "Foothold";  // repo, root org like name.
    public static string AppVersion => "1.6.20";    // version of the: era.database.commit 

    public static string AppDescription => "A agentic oriented collection of tools and services to consolidate code, docs, "+
      "and data together in a structured agentic manner.";    
    public static string OrgCharter => "Foothold are the logical represenation of machines to agents. Its an attempt to provide the landscape for agentic oriented software development.";

    // Session Window Hours
    public const int SessionWindowMins = 60 * 8;

    // Org folder names  App details                                                    
    public static string AppNameLocal => "Foothold";  // partial name of the app, used to find the machine child of the org root.
    public static string AppGatewayFolder => "Gateways";  // harness app folder for gateways.
    public static string AppPresenceFolder => "App Gateway";  // Gateway to represent the app nodes text. 
    public static string AppCredentialStoreFolder => "Credentials";  // Systems secrets vaults name for the org.
    public static string AppTeamFolder => "Team";   // org team folder name for the org.
    public static string AppDeskRolesFolder => "DeskRoles";  // org desk roles folder name for the org.
    public static string AppWorkGroupFolder => "WorkGroups";  // org work groups folder name for the org.

    // MCP result limits, to avoid sending too much data back to the client.  The MCP server will trim the results if they exceed these limits.
    public const int resultMcpMaxCharLength = 24500;
    public const int resultMcpMaxLines = 2000;    

    // Mcp App details.
    public static string McpAppName => "FootholdMCP";
    public const string McpServerName = "footholdmcp";         // the name every CLI and LM Studio should know it by
    public const string McpToolName = "mcp/" + McpServerName;
    // Where it is published. Only used to write Claude's .mcp.json when that isn't there yet.
    public const string McpExePath = @"C:\Active\PublishedFoothold\FootholdMcp.exe";

    // MCP startup in mcp.json, use provider key to name the service connection provider.
    // Used in session creation to identify the which app is requesting from params set in startup.
    public static string McpStartupParamProviderKey => "provider";

    // LM Studio agents require tools to be named in the request, to be enable for the agents.
    public static readonly List<string> availableToolsList = new List<string> {       
      McpToolName 
    };

    // API details 
    public const string ApiVersion = "v1";
    public const string ApiLocalPort = "44344";
    public const string ApiLocalhostUrl = $"https://localhost:{ApiLocalPort}";  // via iis express 

    // Data protection details
    public const string CredentialProtectorName = "Foothold.V6XedNSN3sJiFZoGhq";  // don't change unless
    // starting over with a new org, otherwise existing secrets will be lost. secrets being protected are
    // the ItemProperty of type Password are encrypted in the database.  to decrypt and view them the data
    // protector must be able to access the key used to encrypt them. if the key is lost, the secrets are
    // lost.  the key is stored in the org vault, and is rotated every 90 days. ItemProperties are like
    // apiToken and githubPAT, they are encrypted in the database and decrypted on demand by the data
    // protector. The key is rotated every 90 days, but old keys are still valid for decryption.

    public const int KeyLifetimeDays = 90;  // days before a new key is generated for the data protector, old keys are still valid for decryption.


    // int defaults.
    public const int MaxLogChars = 10_000;
    public const int NameFieldMaxLength = 500;  // Item Name column width and guard.
       
        

    // itemProperty names constants 
    public const string ItApiToken = "ApiToken";
    public const string ItAddedBy = "AddedBy";
    public const string ItBranchName = "BranchName";    
    public const string ItCharter = "Charter";
    public const string ItCode = "Code";
    public const string ItCommitSha = "CommitSha";
    public const string ItConfirmedReady = "Ready";
    public const string ItContinueTodo = "NextTodo";
    public const string ItContextLength = "ContextLength";  
    public const string ItCloseReason = "CloseReason";
    public const string ItCurrentTodo = "CurrentTodo";
    public const string ItCurrentBranch = "CurrentBranch";    
    public const string ItEnabled = "Enabled";
    public const string ItEndsSurvey = "EndsSurvey";
    public const string ItExitCode = "ExitCode";
    public const string ItFailedCount = "FailedCount";
    public const string ItDuration = "Duration";
    public const string ItDrawStatus = "DrawStatus";
    public const string ItExpires = "Expires";
    public const string ItFilter = "Filter";
    public const string ItFromTodo = "FromTodo";
    public const string ItFriendlyName = "FriendlyName";
    public const string ItGithubUser = "GithubUser";
    public const string ItGithubPAT = "GithubPAT";
    public const string ItGithubCreds = "GithubCreds";
    public const string ItIssuedCount = "IssuedCount";
    public const string ItNotes = "Notes";
    public const string ItHasLmStudioPresence = "HasLmStudio";
    public const string ItHasClaudePresence = "HasClaudeCode";
    public const string ItHasGrokPresence = "HasGrok";
    public const string ItIsDirty = "IsDirty";
    public const string ItIsRemote = "IsRemote";
    public const string ItIgnoreFolders = "IgnoreFolders";
    public const string ItIgnoreFiles = "IgnoreFiles";
    public const string ItIgnoreExts = "IgnoreExts";
    public const string ItIssueCount = "IssuedCount";
    public const string ItLastStatusChk = "LastStatusChk";

    public const string ItLastCommitSha = "LastCommitSha";
    public const string ItLastCommitDate = "LastCommitDate";
    public const string ItLastCommitMessage = "LastCommitMsg";
    public const string ItLastCommitAuthor = "LastCommitAuthor";

    public const string ItMaxAttempts = "MaxAttempts";
    public const string ItMachineName = "MachineName";
    public const string ItModelName = "ModelName";
    public const string ItModelKey = "ModelKey";
    public const string ItModelDetails = "ModelDetails";
    public const string ItModifiedCount = "ModifiedCount";
    public const string ItNextQuestion = "NextQuestion";
    public const string ItNumber = "Number";
    public const string ItOnSuccessSendTo = "OnSuccessTo";
    public const string ItOnFailSendTo = "OnFailTo";
    public const string ItOnPushbackSendTo = "OnPushbackTo";
    public const string ItOperator = "Operator";
    public const string ItOption = "Option";
    public const string ItPassedCount = "PassedCount";
    public const string ItPresence = "Presence";
    public const string ItProduced = "Produced";
    public const string ItQuestion = "Question";    
    public const string ItReferenceItem = "RefItem";
    public const string ItReSync = "DoReSync";
    public const string ItResponse = "Response";
    public const string ItRetentionDays = "KeepDays";
    public const string ItDeskRole = "DeskRole";
    public const string ItRoleCommands = "RoleCmds";
    public const string ItRemoteName = "RemoteName";
    public const string ItReplacedBy = "ReplacedBy";
    public const string ItRepoUrl = "RepoUrl";
    public const string ItRequired = "Required";
    public const string ItScore = "Score";
    public const string ItSkippedCount = "SkippedCount";
    public const string ItSkipPermissions = "SkipPerms";
    public const string ItStatus = "Status";
    public const string ItSurvey = "Survey";
    public const string ItSystemPrompt = "SysPrompt";
    public const string ItSystemPromptTemplate = "SysPrompt";    
    public const string ItUserPrompt = "UserPrompt";
    public const string ItUserPromptTemplate = "UserPrompt";
    public const string ItTodoItem = "TodoItem";
    public const string ItTimeoutSec = "TimeoutSec";
    public const string ItTodoDepth = "TodoDepth";
    public const string ItTrackedBranchName = "TrackedBranch";
    public const string ItType = "Type";
    public const string ItUrlBase = "UrlBase";
    public const string ItUntrackedFiles = "UntrackedFiles";
    public const string ItVersion = "Version";
    public const string ItWaitingOn = "WaitingOn";

    // pdf files
    public const string ItAuthors = "Authors";
    public const string ItKind = "Kind";
    public const string ItPageCount = "PageCount";
    public const string ItParsePdfs = "ParsePdfs";
    public const string ItPictureCount = "PictureCount";
    public const string ItSha256 = "Sha256";
    public const string ItSourceDoc = "SourceDoc";
    public const string ItSourceUrl = "SourceUrl";
    public const string ItYear = "Year";

  }

}
