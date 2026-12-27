using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x5x1xInitialFoothold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppSetting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ValueInt = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSetting", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DataTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EditorTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Rank = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EditorTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MediatorLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    CalledAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OpName = table.Column<string>(type: "nvarchar(200)", nullable: false),
                    InputJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OutputJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DurationMs = table.Column<int>(type: "int", nullable: false),
                    Success = table.Column<bool>(type: "bit", nullable: false),
                    ErrorMsg = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediatorLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HarnessAppId = table.Column<int>(type: "int", nullable: false),
                    SysProcessNum = table.Column<int>(type: "int", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MachineName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Created = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ItemTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentTypeId = table.Column<int>(type: "int", nullable: true),
                    Rank = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: -1, nullable: false),
                    EditorId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemTypes_EditorTypes_EditorId",
                        column: x => x.EditorId,
                        principalTable: "EditorTypes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ItemTypes_ItemTypes_ParentTypeId",
                        column: x => x.ParentTypeId,
                        principalTable: "ItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemPropertyDefaults",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemTypeId = table.Column<int>(type: "int", nullable: false),
                    Rank = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DefaultValue = table.Column<string>(type: "nvarchar(max)", maxLength: -1, nullable: false, defaultValue: ""),
                    ValueDataTypeId = table.Column<int>(type: "int", nullable: true),
                    ReferenceItemTypeId = table.Column<int>(type: "int", nullable: true),
                    EditorTypeId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemPropertyDefaults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemPropertyDefaults_DataTypes_ValueDataTypeId",
                        column: x => x.ValueDataTypeId,
                        principalTable: "DataTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemPropertyDefaults_EditorTypes_EditorTypeId",
                        column: x => x.EditorTypeId,
                        principalTable: "EditorTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemPropertyDefaults_ItemTypes_ItemTypeId",
                        column: x => x.ItemTypeId,
                        principalTable: "ItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ItemPropertyDefaults_ItemTypes_ReferenceItemTypeId",
                        column: x => x.ReferenceItemTypeId,
                        principalTable: "ItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    MachineId = table.Column<int>(type: "int", nullable: true),
                    Rank = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ItemTypeId = table.Column<int>(type: "int", nullable: false),
                    IsFolder = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsArchived = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsBinary = table.Column<bool>(type: "bit", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RepositoryId = table.Column<int>(type: "int", nullable: true),
                    GitPath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true, collation: "Latin1_General_100_BIN2"),
                    GitBlobSha = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SizeInBytes = table.Column<long>(type: "bigint", nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: -1, nullable: true),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Created = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "GETUTCDATE()"),
                    Modified = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Indexed = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Items_ItemTypes_ItemTypeId",
                        column: x => x.ItemTypeId,
                        principalTable: "ItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Items_Items_MachineId",
                        column: x => x.MachineId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Items_Items_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Items_Items_RepositoryId",
                        column: x => x.RepositoryId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemProperties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Rank = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    ItemPropertyDefaultId = table.Column<long>(type: "bigint", nullable: true),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", maxLength: -1, nullable: true),
                    ValueHash = table.Column<long>(type: "bigint", nullable: true),
                    ValueDataTypeId = table.Column<int>(type: "int", nullable: true),
                    ReferenceItemTypeId = table.Column<int>(type: "int", nullable: true),
                    EditorTypeId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemProperties_DataTypes_ValueDataTypeId",
                        column: x => x.ValueDataTypeId,
                        principalTable: "DataTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemProperties_EditorTypes_EditorTypeId",
                        column: x => x.EditorTypeId,
                        principalTable: "EditorTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemProperties_ItemPropertyDefaults_ItemPropertyDefaultId",
                        column: x => x.ItemPropertyDefaultId,
                        principalTable: "ItemPropertyDefaults",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemProperties_ItemTypes_ReferenceItemTypeId",
                        column: x => x.ReferenceItemTypeId,
                        principalTable: "ItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemProperties_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "DataTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { -1, "None" },
                    { 1, "Reference" },
                    { 2, "String" },
                    { 3, "Boolean" },
                    { 4, "Char" },
                    { 5, "Int" },
                    { 6, "Long" },
                    { 7, "Short" },
                    { 8, "Decimal" },
                    { 9, "Double" },
                    { 10, "Float" },
                    { 11, "Byte" },
                    { 12, "DateTime" },
                    { 13, "Date" },
                    { 14, "Time" },
                    { 15, "DateTimeOffset" },
                    { 16, "Binary" },
                    { 17, "Guid" }
                });

            migrationBuilder.InsertData(
                table: "EditorTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { -1, "None" },
                    { 1, "Hidden" },
                    { 2, "Boolean" },
                    { 3, "Integer" },
                    { 4, "String" },
                    { 5, "FileName" },
                    { 6, "Date" },
                    { 7, "Time" },
                    { 8, "Decimal" },
                    { 9, "Password" },
                    { 10, "Lookup Type" },
                    { 11, "Lookup Item" },
                    { 12, "Memo" },
                    { 13, "Folder" },
                    { 14, "Relative Folder" },
                    { 15, "URL" },
                    { 16, "Reference" },
                    { 17, "Template" },
                    { 18, "Command Picker" }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1, "NotSet", null, "NotSet", null, 1 },
                    { 10, "McpCommands", null, "McpCommands", 10, 1 },
                    { 20, "Todo Statuses", null, "TodoStatuses", null, 12 },
                    { 30, "Run Status", null, "RunStatus", null, 13 },
                    { 40, "Link Resolution Types", null, "LinkResolutionTypes", null, 15 },
                    { 50, "Draw Status", null, "DrawStatus", null, 21 },
                    { 60, "Survey Status", null, "SurveyStatus", null, 25 },
                    { 70, "Question Types", null, "QuestionTypes", null, 26 },
                    { 80, "Submission Status", null, "SubmissionStatus", null, 27 },
                    { 90, "Testing Statuses", null, "TestSuiteRunStatus", null, 27 },
                    { 1000, "Organization", null, "OrganizationModel", null, 1000 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 456313588L, "3", 3, 1000, "KeepDays", 1, null, 5 },
                    { 475612168L, "", 12, 1000, "Charter", 3, null, 2 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 21, "Not Started", null, "TodoNotStarted", 20, 1 },
                    { 22, "In Progress", null, "TodoInProgress", 20, 2 },
                    { 23, "Complete Forward", null, "TodoCompleteForward", 20, 3 },
                    { 24, "Aborted Push Back", null, "TodoAbortedPushBack", 20, 4 },
                    { 25, "Failed Forward", null, "TodoFailedForward", 20, 5 },
                    { 31, "In Progress", null, "RunInProgress", 30, 1 },
                    { 32, "Completed", null, "RunCompleted", 30, 2 },
                    { 33, "Failed", null, "RunFailed", 30, 3 },
                    { 34, "Ran Without Close", null, "RanWithoutClose", 30, 4 },
                    { 41, "Not Resolved", null, "LinkNotResolved", 40, 1 },
                    { 42, "Resolved", null, "LinkResolved", 40, 2 },
                    { 51, "Draw Issued", null, "DrawIssued", 50, 1 },
                    { 52, "Draw Declined", null, "DrawDeclined", 50, 2 },
                    { 53, "Draw Written", null, "DrawWritten", 50, 3 },
                    { 54, "Draw Accepted", null, "DrawAccepted", 50, 4 },
                    { 55, "Draw Rejected", null, "DrawRejected", 50, 5 },
                    { 61, "Draft State", null, "SurveyDraftState", 60, 1 },
                    { 62, "Open State", null, "SurveyOpenState", 60, 2 },
                    { 63, "Closed State", null, "SurveyClosedState", 60, 3 },
                    { 71, "Single Choice", null, "QuestionSingleChoice", 70, 1 },
                    { 73, "Open Ended", null, "QuestionOpenEnded", 70, 3 },
                    { 81, "In Progress", null, "SubmissionInProgress", 80, 1 },
                    { 82, "Completed", null, "SubmissionCompleted", 80, 2 },
                    { 83, "Invalid", null, "SubmissionInvalid", 80, 3 },
                    { 84, "Abandoned", null, "SubmissionAbandoned", 80, 4 },
                    { 91, "Test Suite In Progress", null, "TestSuiteInProgress", 90, 1 },
                    { 92, "Test Suite Passed", null, "TestSuitePassed", 90, 2 },
                    { 93, "Test Suite Failed", null, "TestSuiteFailed", 90, 3 },
                    { 94, "Test Suite Build Failed", null, "TestSuiteBuildFailed", 90, 4 },
                    { 95, "Test Suite Time Out", null, "TestSuiteTimeOut", 90, 5 },
                    { 1010, "Team of operators folder", null, "TeamModel", 1000, 1010 },
                    { 1020, "Desk roles folder", null, "DeskRolesModel", 1000, 1020 },
                    { 1030, "The machine representing the apps run on.", null, "MachineModel", 1000, 1030 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[] { 325878663L, "", 4, 1030, "MachineName", 3, null, 2 });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1015, "a team member that sits at a desk.", null, "TeamMemberModel", 1010, 1015 },
                    { 1025, "Desk role", null, "DeskRoleModel", 1020, 1025 },
                    { 1100, "A machines gateways folder", null, "GatewaysModel", 1030, 1100 },
                    { 1200, "Org Credential Store", null, "CredentialStoreModel", 1030, 1200 },
                    { 1240, "Work Group is a set of desks.", null, "WorkGroupModel", 1030, 1240 },
                    { 1300, "Project Folder on a machine with change tracking.", null, "ProjectFolderModel", 1030, 1300 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 5204869L, "", 18, 1025, "RoleCmds", 2, 10, 2 },
                    { 177778582L, "0", 2, 1100, "HasClaudeCode", 2, null, 3 },
                    { 325952297L, "", 12, 1300, "IgnoreFolders", 4, null, 2 },
                    { 339838129L, "", 12, 1015, "SysPrompt", 2, null, 2 },
                    { 439258327L, "", 12, 1240, "Notes", 5, null, 2 },
                    { 1198186868L, "", 12, 1300, "IgnoreFiles", 5, null, 2 },
                    { 1459003266L, "", 12, 1300, "IgnoreExts", 6, null, 2 },
                    { 1528483721L, "0", 2, 1100, "HasGrok", 4, null, 3 },
                    { 1850729303L, "0", 2, 1100, "HasLmStudio", 3, null, 3 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1110, "The Human via App UI Gateway", null, "PresenceAppUiGatewayModel", 1100, 1110 },
                    { 1120, "Lm Studio Gateway", null, "PresenceLmStudioGatewayModel", 1100, 1120 },
                    { 1130, "Claude Gateway", null, "PresenceClaudeGatewayModel", 1100, 1130 },
                    { 1140, "Grok Gateway", null, "PresenceGrokGatewayModel", 1100, 1140 },
                    { 1201, "GitHub Credential", null, "GitHubCredentialModel", 1200, 1201 },
                    { 1243, "Stopping, Log Desk", null, "DeskLogModel", 1240, 1243 },
                    { 1245, "Agents Desk provides system prompt and tool suggestions.", null, "DeskModel", 1240, 1245 },
                    { 1310, "Relative Folder", null, "RelativeFolderModel", 1300, 1310 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 142947260L, "", 10, 1245, "OnFailTo", 6, 1245, 5 },
                    { 166750763L, "0", 2, 1140, "DoReSync", 4, null, 3 },
                    { 269819206L, "0", 2, 1245, "Enabled", 11, null, 3 },
                    { 304913792L, "", 9, 1201, "GithubPAT", 2, null, 2 },
                    { 362178537L, "", 10, 1243, "Operator", 5, 1015, 5 },
                    { 363465887L, "3", 3, 1245, "MaxAttempts", 4, null, 5 },
                    { 584324174L, "", 4, 1201, "GithubUser", 1, null, 2 },
                    { 586668745L, "", 12, 1201, "Notes", 4, null, 2 },
                    { 663728663L, "0", 2, 1120, "DoReSync", 4, null, 3 },
                    { 750639077L, "", 10, 1245, "OnPushbackTo", 5, 1245, 5 },
                    { 836611298L, "", 9, 1120, "ApiToken", 2, null, 2 },
                    { 929681629L, "0", 10, 1245, "DeskRole", 12, 1025, 5 },
                    { 1020558628L, "", 17, 1245, "SysPrompt", 9, null, 2 },
                    { 1180852676L, "", 4, 1120, "UrlBase", 3, null, 2 },
                    { 1536099879L, "", 10, 1245, "Operator", 10, 1015, 5 },
                    { 1566553235L, "1", 2, 1243, "Enabled", 11, null, 3 },
                    { 1857342855L, "", 6, 1201, "Expires", 3, null, 13 },
                    { 1871060456L, "", 10, 1245, "OnSuccessTo", 7, 1245, 5 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1115, "App Users Presence", null, "PresModelHumanModel", 1110, 1115 },
                    { 1125, "Specific Lm Studio Model", null, "PresModelLmStudioModel", 1120, 1125 },
                    { 1135, "Claude Model", null, "PresModelClaudeModel", 1130, 1135 },
                    { 1145, "Grok Model", null, "PresModelGrokModel", 1140, 1145 },
                    { 1250, "Todo is the charge to complete a task. provides the user prompt.", null, "TodoModel", 1245, 1250 },
                    { 1315, "Relative File", null, "RelativeFileModel", 1310, 1315 },
                    { 1400, "GitHub Repo holds details to a GitHub repository", null, "GithubRepoModel", 1310, 1400 },
                    { 1410, "A Git changed tracked folder", null, "GitFolderModel", 1310, 1410 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 73567884L, "1", 2, 1135, "SkipPerms", 2, null, 3 },
                    { 74718405L, "", 4, 1125, "ModelKey", 10, null, 2 },
                    { 113935762L, "21", 10, 1250, "Status", 11, 20, 5 },
                    { 130475787L, "", 17, 1250, "UserPrompt", 9, null, 2 },
                    { 160940255L, "", 10, 1250, "FromTodo", 8, 1250, 5 },
                    { 280490522L, "", 4, 1400, "LastCommitSha", 15, null, 2 },
                    { 283286235L, "", 4, 1400, "RemoteName", 17, null, 2 },
                    { 287228120L, "0", 3, 1400, "ModifiedCount", 12, null, 5 },
                    { 349083102L, "", 4, 1400, "RepoUrl", 18, null, 2 },
                    { 366553230L, "", 4, 1125, "ModelName", 9, null, 2 },
                    { 383415880L, "", 10, 1015, "Presence", 1, 1125, 5 },
                    { 650024280L, "0", 2, 1250, "Ready", 12, null, 3 },
                    { 668839993L, "0", 3, 1400, "UntrackedFiles", 10, null, 5 },
                    { 821860583L, "", 16, 1250, "RefItem", 10, null, 5 },
                    { 895365852L, "", 4, 1145, "ModelKey", 1, null, 2 },
                    { 1352953170L, "1", 3, 1250, "TodoDepth", 6, null, 5 },
                    { 1353009554L, "", 10, 1400, "GithubCreds", 19, 1201, 5 },
                    { 1390726910L, "", 6, 1400, "LastStatusChk", 14, null, 12 },
                    { 1399655869L, "", 12, 1125, "ModelDetails", 7, null, 2 },
                    { 1416855946L, "0", 2, 1400, "IsDirty", 13, null, 3 },
                    { 1710441521L, "", 10, 1245, "CurrentTodo", 2, 1250, 5 },
                    { 1845248307L, "100000", 3, 1125, "ContextLength", 8, null, 5 },
                    { 1872160959L, "", 4, 1135, "ModelKey", 1, null, 2 },
                    { 2052256782L, "", 12, 1250, "CloseReason", 7, null, 2 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1255, "Todo attempt is the results of the desk agents work.", null, "TodoAttemptModel", 1250, 1255 },
                    { 1405, "GitHub Repo Branch are the branches available.", null, "GithubRepoBranchModel", 1400, 1405 },
                    { 1415, "a Git change tracked file", null, "GitFileModel", 1410, 1415 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 157522513L, "", 4, 1405, "BranchName", 20, null, 2 },
                    { 184314652L, "", 12, 1255, "Response", 6, null, 2 },
                    { 214262599L, "", 10, 1255, "Operator", 5, 1010, 5 },
                    { 301424264L, "31", 10, 1255, "Status", 10, 30, 5 },
                    { 376854609L, "0", 2, 1405, "IsRemote", 17, null, 3 },
                    { 608337649L, "", 4, 1405, "TrackedBranch", 16, null, 2 },
                    { 759937977L, "", 6, 1405, "LastCommitDate", 14, null, 12 },
                    { 837067333L, "", 12, 1255, "UserPrompt", 7, null, 2 },
                    { 847174556L, "0", 10, 1400, "CurrentBranch", 16, 1405, 5 },
                    { 947191630L, "", 4, 1405, "LastCommitAuthor", 12, null, 2 },
                    { 1480208359L, "", 12, 1405, "LastCommitMsg", 13, null, 2 },
                    { 1608508202L, "", 12, 1255, "SysPrompt", 8, null, 2 },
                    { 1846729060L, "", 10, 1255, "NextTodo", 9, 1250, 5 },
                    { 1924590403L, "", 4, 1405, "FriendlyName", 19, null, 2 },
                    { 1948288295L, "", 4, 1405, "LastCommitSha", 15, null, 2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppSetting_Key",
                table: "AppSetting",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DataTypes_Name",
                table: "DataTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EditorTypes_Name",
                table: "EditorTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_EditorTypeId",
                table: "ItemProperties",
                column: "EditorTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_ItemId",
                table: "ItemProperties",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_ItemId_Name",
                table: "ItemProperties",
                columns: new[] { "ItemId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_ItemPropertyDefaultId",
                table: "ItemProperties",
                column: "ItemPropertyDefaultId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_Name",
                table: "ItemProperties",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_Name_ValueHash",
                table: "ItemProperties",
                columns: new[] { "Name", "ValueHash" });

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_Rank",
                table: "ItemProperties",
                column: "Rank");

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_ReferenceItemTypeId",
                table: "ItemProperties",
                column: "ReferenceItemTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemProperties_ValueDataTypeId",
                table: "ItemProperties",
                column: "ValueDataTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPropertyDefaults_EditorTypeId",
                table: "ItemPropertyDefaults",
                column: "EditorTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPropertyDefaults_ItemTypeId_Key",
                table: "ItemPropertyDefaults",
                columns: new[] { "ItemTypeId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemPropertyDefaults_ReferenceItemTypeId",
                table: "ItemPropertyDefaults",
                column: "ReferenceItemTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPropertyDefaults_ValueDataTypeId",
                table: "ItemPropertyDefaults",
                column: "ValueDataTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_ItemTypeId",
                table: "Items",
                column: "ItemTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_MachineId_ItemTypeId",
                table: "Items",
                columns: new[] { "MachineId", "ItemTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Items_ParentId",
                table: "Items",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_RepositoryId",
                table: "Items",
                column: "RepositoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemTypes_EditorId",
                table: "ItemTypes",
                column: "EditorId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemTypes_Name",
                table: "ItemTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemTypes_ParentTypeId",
                table: "ItemTypes",
                column: "ParentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemTypes_ParentTypeId_Rank",
                table: "ItemTypes",
                columns: new[] { "ParentTypeId", "Rank" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppSetting");

            migrationBuilder.DropTable(
                name: "ItemProperties");

            migrationBuilder.DropTable(
                name: "MediatorLogs");

            migrationBuilder.DropTable(
                name: "Sessions");

            migrationBuilder.DropTable(
                name: "ItemPropertyDefaults");

            migrationBuilder.DropTable(
                name: "Items");

            migrationBuilder.DropTable(
                name: "DataTypes");

            migrationBuilder.DropTable(
                name: "ItemTypes");

            migrationBuilder.DropTable(
                name: "EditorTypes");
        }
    }
}
