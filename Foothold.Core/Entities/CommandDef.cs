using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Foothold.Core.Constants;
using Foothold.Core.Extensions;

namespace Foothold.Core.Entities {

  // Represents a mcp command definition in the system. used with DeskRoles to name the commands
  // that should be presented to the agent for the desk.
  public class CommandDef {
    public int Id { get; set; } = 0;    
    public string Code { get; set; } = string.Empty;
    public string McpCode { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

  }

  public class CommandDefConfiguration : IEntityTypeConfiguration<CommandDef> {
    public void Configure(EntityTypeBuilder<CommandDef> builder) {
      builder.ToTable("CommandDefs");
      builder.HasKey(c => c.Id);      
      builder.Property(c => c.Code).IsRequired().HasMaxLength(100);
      builder.Property(c => c.McpCode).HasMaxLength(100);
      builder.Property(c => c.Group).IsRequired().HasMaxLength(100);
      builder.Property(c => c.Description).HasMaxLength(500);

      builder.HasIndex(x => x.Code).IsUnique();

      var seedData = Enum.GetValues(typeof(ACmd))
        .Cast<ACmd>()
        .Select((cmd, index) => new CommandDef {
          Id = (int)cmd,
          Code = cmd.ToString(),
          McpCode = cmd.McpCode(),
          Group = cmd.Group(),
          Description = cmd.Described()          
        })
        .ToList();

      builder.HasData(seedData);
    }
  }

  // Ids are stored in desk roles: never renumber or reuse one.
  public enum ACmd {
    // Discovery & Core Lookups
    /// <summary>HTTP 200 OK — Fetch full item payload.</summary>
    CmdGetItem = 200,
    /// <summary>311 Info — Fetch item type classification/metadata.</summary>
    CmdGetItemType = 311,
    /// <summary>411 Directory — List available projects.</summary>
    CmdListProjects = 411,
    /// <summary>777 Jackpot — Search items by name.</summary>
    CmdSearch = 777,
    /// <summary>778 (+1) — Search inside files and notes.</summary>
    CmdSearchContent = 778,
    /// <summary>911 Emergency — Get tool help and command usage.</summary>
    CmdHelp = 911,

    // Item Mutation & Content Editing (2xx HTTP Success / Creation)
    /// <summary>Base 210 — Overwrite item content.</summary>
    CmdUpdateItemContent = 210,
    /// <summary>211 (+1) — Append lines to the end of item content.</summary>
    CmdAppendItemContent = 211,
    /// <summary>212 Swap — Replace matching content in place.</summary>
    CmdReplaceContent = 212,
    /// <summary>204/214 No Content — Delete specific lines from item content.</summary>
    CmdDeleteItemContentLines = 214,

    // Filesystem (7xx Unix Permissions)
    /// <summary>chmod 744 — Make a new file in a project.</summary>
    CmdAddFile = 744,
    /// <summary>chmod 755 — Make a new folder in a project.</summary>
    CmdAddFolder = 755,

    // Names and properties
    /// <summary>201 Created — Update an item's display name.</summary>
    CmdUpdateItemName = 201,
    /// <summary>202 Accepted — Update a custom property on an item.</summary>
    CmdUpdateItemProperty = 202,

    /// <summary>100 Continue — Start on a todo, which unlocks the desk's tools.</summary>
    CmdCheckIn = 100,

    // Closing a todo (4xx Approvals & Rejections). Failing one is only done by the line that runs them.
    /// <summary>401 Cleared (#1) — Pass quality review.</summary>
    CmdReviewPass = 401,
    /// <summary>403 Forbidden — Send a todo back.</summary>
    CmdRejectTodo = 403,
    /// <summary>404 Not Found — Fail quality review (standards not met).</summary>
    CmdReviewFail = 404,
    /// <summary>420 ("42" Answer to Everything) — Complete a todo item.</summary>
    CmdCompleteTodo = 420,

    // Testing
    /// <summary>222 — Build it, run it, read it: run a test suite.</summary>
    CmdRunTests = 222,

    // Surveys & Polling (1xxx "100%" Consensus)
    /// <summary>Base 1000 — Create a new survey.</summary>
    CmdAddSurvey = 1000,
    /// <summary>1010 — Add a question to a survey.</summary>
    CmdAddQuestion = 1010,
    /// <summary>1020 — Add an answer option to a survey question.</summary>
    CmdAddOption = 1020,
    /// <summary>1100 (100% Open) — Open a survey for submissions.</summary>
    CmdOpenSurvey = 1100,
    /// <summary>1104 (4 = Stop) — Close a survey to new submissions.</summary>
    CmdCloseSurvey = 1104,
    /// <summary>1111 (Tally bars) — Retrieve aggregated survey results.</summary>
    CmdSurveyResults = 1111,
    /// <summary>Base 1200 — Start a new survey submission.</summary>
    CmdAddSubmission = 1200,
    /// <summary>1201 (+1) — Record an answer for a submission.</summary>
    CmdAddAnswer = 1201,
    /// <summary>1204 (204 No Content) — Skip a survey question.</summary>
    CmdSkipAnswer = 1204,

    // Patterns & Draws (3xx Casino / Symmetry / Obsolete)
    /// <summary>Base 300 — Create a new generative pattern blueprint.</summary>
    CmdAddPattern = 300,
    /// <summary>303 (3D) — Add a dimension axis to a pattern.</summary>
    CmdAddPatDimension = 303,
    /// <summary>305 Slots — Add a selectable option to a pattern dimension.</summary>
    CmdAddPatDimOption = 305,
    /// <summary>321 Blackjack ("Hit me") — Pull the next candidate draw.</summary>
    CmdGetNextDraw = 321,
    /// <summary>369 Tesla/Harmony — Accept and lock in the current draw.</summary>
    CmdAcceptDraw = 369,
    /// <summary>386 ("86'd" / Legacy) — Reject and discard the current draw.</summary>
    CmdRejectDraw = 386,

    // Org, Desks & Teams (5xx Workday & 6xx Rosters)
    /// <summary>Base 500 — Define a Workgroup.(a folder that holds desks) </summary>
    CmdAddWorkGroup = 500,
    /// <summary>503 — Define a role for desks. The owner gives it its tools.</summary>
    CmdAddDeskRole = 503,
    /// <summary>505 Workspace — Create an organization desk.</summary>
    CmdAddDesk = 505,
    /// <summary>509 ("9-to-5" / "5-to-9") — Assign a todo to a desk.</summary>
    CmdAddTodo = 509,
    /// <summary>529 — Mark a todo item as ready for execution.</summary>
    CmdSetTodoReady = 529,
    /// <summary>Base 600 — Create a new agent team.(folder for Team Members)</summary>
    CmdAddTeam = 600,
    /// <summary>611 (11 players on a squad) — Add a member to a team.</summary>
    CmdAddTeamMember = 611,
  }

  public static class ACmdExts {
    // One line per command. Forgetting one stops the seed data from building, so it can't go unnoticed.
    private static (string Name, string Group, string Desc) Info(this ACmd cmd) => cmd switch {
      ACmd.CmdHelp => (CmdExts.CmdHelp, CmdExts.CmdGroupQuery, CmdExts.CmdHelpDesc),
      ACmd.CmdListProjects => (CmdExts.CmdListProjects, CmdExts.CmdGroupQuery, CmdExts.CmdListProjectsDesc),
      ACmd.CmdSearch => (CmdExts.CmdSearch, CmdExts.CmdGroupQuery, CmdExts.CmdSearchDesc),
      ACmd.CmdSearchContent => (CmdExts.CmdSearchContent, CmdExts.CmdGroupQuery, CmdExts.CmdSearchContentDesc),
      ACmd.CmdGetItem => (CmdExts.CmdGetItem, CmdExts.CmdGroupQuery, CmdExts.CmdGetItemDesc),
      ACmd.CmdGetItemType => (CmdExts.CmdGetItemType, CmdExts.CmdGroupQuery, CmdExts.CmdGetItemTypeDesc),
      ACmd.CmdReplaceContent => (CmdExts.CmdReplaceContent, CmdExts.CmdGroupEdit, CmdExts.CmdReplaceContentDesc),
      ACmd.CmdAppendItemContent => (CmdExts.CmdAppendItemContent, CmdExts.CmdGroupEdit, CmdExts.CmdAppendItemContentDesc),
      ACmd.CmdDeleteItemContentLines => (CmdExts.CmdDeleteItemContentLines, CmdExts.CmdGroupEdit, CmdExts.CmdDeleteItemContentLinesDesc),
      ACmd.CmdUpdateItemContent => (CmdExts.CmdUpdateItemContent, CmdExts.CmdGroupEdit, CmdExts.CmdUpdateItemContentDesc),
      ACmd.CmdUpdateItemName => (CmdExts.CmdUpdateItemName, CmdExts.CmdGroupEdit, CmdExts.CmdUpdateItemNameDesc),
      ACmd.CmdUpdateItemProperty => (CmdExts.CmdUpdateItemProperty, CmdExts.CmdGroupEdit, CmdExts.CmdUpdateItemPropertyDesc),
      ACmd.CmdAddFile => (CmdExts.CmdAddFile, CmdExts.CmdGroupEdit, CmdExts.CmdAddFileDesc),
      ACmd.CmdAddFolder => (CmdExts.CmdAddFolder, CmdExts.CmdGroupEdit, CmdExts.CmdAddFolderDesc),
      ACmd.CmdCheckIn => (CmdExts.CmdCheckIn, CmdExts.CmdGroupTodo, CmdExts.CmdCheckInDesc),
      ACmd.CmdCompleteTodo => (CmdExts.CmdCompleteTodo, CmdExts.CmdGroupTodo, CmdExts.CmdCompleteTodoDesc),
      ACmd.CmdRejectTodo => (CmdExts.CmdRejectTodo, CmdExts.CmdGroupTodo, CmdExts.CmdRejectTodoDesc),
      ACmd.CmdReviewPass => (CmdExts.CmdReviewPass, CmdExts.CmdGroupTodo, CmdExts.CmdReviewPassDesc),
      ACmd.CmdReviewFail => (CmdExts.CmdReviewFail, CmdExts.CmdGroupTodo, CmdExts.CmdReviewFailDesc),
      ACmd.CmdRunTests => (CmdExts.CmdRunTests, CmdExts.CmdGroupTest, CmdExts.CmdRunTestsDesc),
      ACmd.CmdAddSurvey => (CmdExts.CmdAddSurvey, CmdExts.CmdGroupSurvey, CmdExts.CmdAddSurveyDesc),
      ACmd.CmdAddQuestion => (CmdExts.CmdAddQuestion, CmdExts.CmdGroupSurvey, CmdExts.CmdAddQuestionDesc),
      ACmd.CmdAddOption => (CmdExts.CmdAddQuestionOption, CmdExts.CmdGroupSurvey, CmdExts.CmdAddQuestionOptionDesc),
      ACmd.CmdOpenSurvey => (CmdExts.CmdOpenSurvey, CmdExts.CmdGroupSurvey, CmdExts.CmdOpenSurveyDesc),
      ACmd.CmdCloseSurvey => (CmdExts.CmdCloseSurvey, CmdExts.CmdGroupSurvey, CmdExts.CmdCloseSurveyDesc),
      ACmd.CmdSurveyResults => (CmdExts.CmdSurveyResults, CmdExts.CmdGroupSurvey, CmdExts.CmdSurveyResultsDesc),
      ACmd.CmdAddSubmission => (CmdExts.CmdAddSubmission, CmdExts.CmdGroupSurvey, CmdExts.CmdAddSubmissionDesc),
      ACmd.CmdAddAnswer => (CmdExts.CmdAddAnswer, CmdExts.CmdGroupSurvey, CmdExts.CmdAddAnswerDesc),
      ACmd.CmdSkipAnswer => (CmdExts.CmdSkipAnswer, CmdExts.CmdGroupSurvey, CmdExts.CmdSkipAnswerDesc),
      ACmd.CmdAddPattern => (CmdExts.CmdAddPattern, CmdExts.CmdGroupPattern, CmdExts.CmdAddPatternDesc),
      ACmd.CmdAddPatDimension => (CmdExts.CmdAddPatDimension, CmdExts.CmdGroupPattern, CmdExts.CmdAddPatDimensionDesc),
      ACmd.CmdAddPatDimOption => (CmdExts.CmdAddPatDimOption, CmdExts.CmdGroupPattern, CmdExts.CmdAddPatDimOptionDesc),
      ACmd.CmdGetNextDraw => (CmdExts.CmdGetNextDraw, CmdExts.CmdGroupPattern, CmdExts.CmdGetNextDrawDesc),
      ACmd.CmdAcceptDraw => (CmdExts.CmdAcceptDraw, CmdExts.CmdGroupPattern, CmdExts.CmdAcceptDrawDesc),
      ACmd.CmdRejectDraw => (CmdExts.CmdRejectDraw, CmdExts.CmdGroupPattern, CmdExts.CmdRejectDrawDesc),
      ACmd.CmdAddWorkGroup => (CmdExts.CmdAddWorkGroup, CmdExts.CmdGroupManagement, CmdExts.CmdAddWorkGroupDesc),
      ACmd.CmdAddDeskRole => (CmdExts.CmdAddDeskRole, CmdExts.CmdGroupManagement, CmdExts.CmdAddDeskRoleDesc),
      ACmd.CmdAddDesk => (CmdExts.CmdAddDesk, CmdExts.CmdGroupManagement, CmdExts.CmdAddDeskDesc),
      ACmd.CmdAddTodo => (CmdExts.CmdAddTodo, CmdExts.CmdGroupManagement, CmdExts.CmdAddTodoDesc),
      ACmd.CmdSetTodoReady => (CmdExts.CmdSetTodoReady, CmdExts.CmdGroupManagement, CmdExts.CmdSetTodoReadyDesc),
      ACmd.CmdAddTeam => (CmdExts.CmdAddTeam, CmdExts.CmdGroupManagement, CmdExts.CmdAddTeamDesc),
      ACmd.CmdAddTeamMember => (CmdExts.CmdAddTeamMember, CmdExts.CmdGroupManagement, CmdExts.CmdAddTeamMemberDesc),
      _ => throw new InvalidOperationException($"{cmd} is missing from ACmdExts.Info.")
    };

    public static string McpCode(this ACmd cmd) => cmd.Info().Name;
    public static string Group(this ACmd cmd) => cmd.Info().Group;
    public static string Described(this ACmd cmd) => cmd.Info().Desc;
  }

  // Constants because the McpTool attribute needs them. Agents read the descriptions to choose a tool.
  public static class CmdExts {
    public const string CmdGroupQuery = "query";

    public const string CmdHelp = "help";
    public const string CmdHelpDesc = "Explains how Foothold is organized and which tool to use.";
    public const string CmdListProjects = "listProjects";
    public const string CmdListProjectsDesc = "Lists the project folders on every machine, with their ids.";
    public const string CmdSearch = "search";
    public const string CmdSearchDesc = "Finds items by part of their name, by type, or both: files, folders, desks, todos. " +
      "Total says how many matched. Call again with start = Next until it is gone. For text inside files use searchContent.";
    public const string CmdSearchContent = "searchContent";
    public const string CmdSearchContentDesc = "Finds text inside files, and in the notes of other items, with the line numbers. " +
      "Takes the text literally, as part of one line, and ignores case. Set inItemId to a project, folder, file or other item to look only there and below it, and " +
      "nameContains to something like .cs. Pages by item: call again with start = Next until it is gone.";

    public const string CmdGetItem = "getItem";
    public const string CmdGetItemDesc = "Reads any item by id: a file's text, a folder's contents, a todo, and its properties. " +
      "Long items come in pages. Call again with startLine = NextLine or startNode = NextNode until they are gone. " +
      "ContentHash is what the edit tools take as expectedHash.";
    public const string CmdGetItemType = "getItemTypes";

    public const string CmdGetItemTypeDesc = "Lists item types, not items. 0 lists the lookup groups and the tree types with how many " +
      "items each has. A group's id lists its values, such as the todo statuses. For the items of a type use search with byType.";


    public const string CmdGroupEdit = "edit";
    public const string CmdReplaceContent = "replaceContent";
    public const string CmdReplaceContentDesc = "Replaces text in an item's content: a file, or the notes of any other item, such as a todo. " +
      "oldText must match exactly one place, so include the lines around it if it repeats. " +
      "Returns the changed lines and a new ContentHash for the next edit.";
    public const string CmdAppendItemContent = "appendItemContent";
    public const string CmdAppendItemContentDesc = "Adds lines to the end of an item's content: a file, or the notes of any other item. " +
      "Returns a new ContentHash for the next edit.";
    public const string CmdDeleteItemContentLines = "deleteItemContentLines";
    public const string CmdDeleteItemContentLinesDesc = "Deletes lines startLine to endLine from an item's content, both included. " +
      "Line numbers move with every edit, so read them again first if anything changed. Returns the lines around the gap and a new ContentHash.";
    public const string CmdUpdateItemContent = "updateItemContent";
    public const string CmdUpdateItemContentDesc = "Overwrites all of an item's content. For anything smaller use replaceContent, " +
      "which can't lose the rest of it.";
    public const string CmdUpdateItemName = "updateItemName";
    public const string CmdUpdateItemNameDesc = "Renames any item. A file or folder is renamed on disk too, and what is inside a folder follows. " +
      "Doesn't move anything, and doesn't change the text of files that mention the old name: find those with searchContent.";
    public const string CmdUpdateItemProperty = "updateItemProperty";
    public const string CmdUpdateItemPropertyDesc = "Sets one of an item's properties, by the name getItem lists it under. " +
      "Where the value comes from a list, such as a todo's Status, give the id. A wrong one is refused with the choices. Passwords can't be set.";
    public const string CmdAddFile = "addFile";
    public const string CmdAddFileDesc = "Makes a new file with its text, in a project folder or a folder inside one. Never overwrites: " +
      "for a file that exists use the edit tools. Returns the new item's id and the ContentHash for its first edit.";
    public const string CmdAddFolder = "addFolder";
    public const string CmdAddFolderDesc = "Makes a new folder in a project folder or a folder inside one. Returns its id, which addFile takes as parentId.";

    public const string CmdGroupTodo = "todo";
    public const string CmdCheckIn = "checkIn";
    public const string CmdCheckInDesc = "Start here with the id of the todo you were given. Returns your instructions and unlocks the tools you need for it. " +
      "Until then every other tool is locked, except help. The tools lock again when you close the todo.";
    public const string CmdCompleteTodo = "completeTodo";
    public const string CmdCompleteTodoDesc = "Closes the todo you are working on as done, and sends a new one with your note to the next desk. " +
      "Call it once, when all the work is finished. Give producedItemId if you made one item that the next desk should work on.";
    public const string CmdRejectTodo = "rejectTodo";
    public const string CmdRejectTodoDesc = "Closes the todo you are working on because it can't be done as asked, and sends it back with your reason. " +
      "Say what is missing or wrong, so that it can be fixed.";
    public const string CmdReviewPass = "reviewPass";
    public const string CmdReviewPassDesc = "For a review: closes the todo you are working on as approved, and sends the original request on to the next desk with your notes.";
    public const string CmdReviewFail = "reviewFail";
    public const string CmdReviewFailDesc = "For a review: closes the todo you are working on as not approved, and sends the original request back with your notes " +
      "and what has to change.";

    public const string CmdGroupTest = "test";
    public const string CmdRunTests = "runTests";
    public const string CmdRunTestsDesc = "Builds the project of a test suite and runs its tests. Waits for the end, which can take a minute or more. " +
      "Returns the counts with the failed tests or the build errors, and keeps the whole output in a test result below the suite. " +
      "To find the suites use search with byType 1340.";

    public const string CmdGroupSurvey = "survey";
    public const string CmdAddSurvey = "addSurvey";
    public const string CmdAddSurveyDesc = "Starts a new survey, as a draft, in a project folder or a folder inside one. Then add all of its questions, " +
      "then the options of the choice questions, and open it.";
    public const string CmdAddQuestion = "addQuestion";
    public const string CmdAddQuestionDesc = "Adds a question at the end of a draft survey. It either has options to pick one from, or takes any text. " +
      "Add every question before the options, because an option can only branch to a question that exists.";
    public const string CmdAddQuestionOption = "addQuestionOption";
    public const string CmdAddQuestionOptionDesc = "Adds an option to a choice question of a draft survey. Picking it leads to the next question, " +
      "unless it names a later one or ends the survey.";
    public const string CmdOpenSurvey = "openSurvey";
    public const string CmdOpenSurveyDesc = "Opens a survey for submissions, after checking that it can be taken to the end. Its questions can't be changed after this.";
    public const string CmdCloseSurvey = "closeSurvey";
    public const string CmdCloseSurveyDesc = "Closes a survey, so that it takes no more answers. Submissions that aren't finished are marked abandoned.";
    public const string CmdSurveyResults = "surveyResults";
    public const string CmdSurveyResultsDesc = "Counts the answers of a closed survey: per question and option, by which model, with the texts and scores. " +
      "While a survey is open it shows all the questions, but only your own answers.";
    public const string CmdAddSubmission = "addSubmission";
    public const string CmdAddSubmissionDesc = "Start here to take a survey. Returns what it is about and the first question. " +
      "Each todo has one submission, so calling it again goes on where you were.";
    public const string CmdAddAnswer = "addAnswer";
    public const string CmdAddAnswerDesc = "Answers the question that your submission is at, and returns the next one. " +
      "An answer can't be changed. When Status is Finished, that was the last question.";
    public const string CmdSkipAnswer = "skipAnswer";
    public const string CmdSkipAnswerDesc = "Passes the question that your submission is at, when it isn't required, and returns the next one.";

    public const string CmdGroupPattern = "pattern";
    public const string CmdAddPattern = "addPattern";
    public const string CmdAddPatternDesc = "Starts a new pattern, in the organization, a project folder or a folder inside one. " +
      "A pattern has dimensions with options, and every draw takes one option of each.";
    public const string CmdAddPatDimension = "addPatDimension";
    public const string CmdAddPatDimensionDesc = "Adds a dimension to a pattern, with its options. Every dimension needs at least one option before you can draw.";
    public const string CmdAddPatDimOption = "addPatDimOption";
    public const string CmdAddPatDimOptionDesc = "Adds one more option to a dimension of a pattern.";
    public const string CmdGetNextDraw = "getNextDraw";
    public const string CmdGetNextDrawDesc = "Draws from a pattern: returns one option of every dimension, to work with. Options that came up least go first. " +
      "Each call makes a new draw, so call it once for each thing that you make.";
    public const string CmdAcceptDraw = "acceptDraw";
    public const string CmdAcceptDrawDesc = "Accepts a draw, and keeps with it which item was made from it.";
    public const string CmdRejectDraw = "rejectDraw";
    public const string CmdRejectDrawDesc = "Rejects a draw whose values don't work together, and returns a new one in its place.";

    public const string CmdGroupManagement = "management";
    public const string CmdAddWorkGroup = "addWorkGroup";
    public const string CmdAddWorkGroupDesc = "Makes a new work group, which is a folder for desks, inside another work group. To find those use search with byType 1240.";
    public const string CmdAddDeskRole = "addDeskRole";
    public const string CmdAddDeskRoleDesc = "Makes a new desk role, without any tools. Only the owner can choose those, in the app. " +
      "To find the folder for it use search with byType 1020.";
    public const string CmdAddDesk = "addDesk";
    public const string CmdAddDeskDesc = "Makes a new desk in a work group. It starts without a role, and not enabled. Only the owner can set its DeskRole, in the app. " +
      "Set the rest with updateItemProperty, such as Operator, SysPrompt and OnSuccessTo.";
    public const string CmdAddTodo = "addTodo";
    public const string CmdAddTodoDesc = "Puts a new todo on a desk. It can't be started until it is marked ready, with setTodoReady or by the owner. " +
      "To find the desks use search with byType 1245.";
    public const string CmdSetTodoReady = "setTodoReady";
    public const string CmdSetTodoReadyDesc = "Marks a todo ready, so that its desk can start on it. Do this last, when the todo says all that it has to. " +
      "Only for a desk that is Enabled. On any other the owner does it, in the app.";
    public const string CmdAddTeam = "addTeam";
    public const string CmdAddTeamDesc = "Makes a new team, which is a folder for team members, inside another team. To find those use search with byType 1010.";
    public const string CmdAddTeamMember = "addTeamMember";
    public const string CmdAddTeamMemberDesc = "Adds a member to a team. Set its Presence to a model with updateItemProperty. After that it can be the Operator of a desk.";

  }

}
