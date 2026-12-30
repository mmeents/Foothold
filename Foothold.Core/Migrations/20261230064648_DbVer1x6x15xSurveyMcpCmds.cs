using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x15xSurveyMcpCmds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 1000, "CmdAddSurvey", "Starts a new survey, as a draft, in a project folder or a folder inside one. Then add all of its questions, then the options of the choice questions, and open it.", "survey", "addSurvey" },
                    { 1010, "CmdAddQuestion", "Adds a question at the end of a draft survey. It either has options to pick one from, or takes any text. Add every question before the options, because an option can only branch to a question that exists.", "survey", "addQuestion" },
                    { 1020, "CmdAddOption", "Adds an option to a choice question of a draft survey. Picking it leads to the next question, unless it names a later one or ends the survey.", "survey", "addQuestionOption" },
                    { 1100, "CmdOpenSurvey", "Opens a survey for submissions, after checking that it can be taken to the end. Its questions can't be changed after this.", "survey", "openSurvey" },
                    { 1104, "CmdCloseSurvey", "Closes a survey, so that it takes no more answers. Submissions that aren't finished are marked abandoned.", "survey", "closeSurvey" },
                    { 1111, "CmdSurveyResults", "Counts the answers of a survey: per question and option, by which model, with the texts and scores. Works while it is open too, and says so with Partial.", "survey", "surveyResults" },
                    { 1200, "CmdAddSubmission", "Start here to take a survey. Returns what it is about and the first question. Each todo has one submission, so calling it again goes on where you were.", "survey", "addSubmission" },
                    { 1201, "CmdAddAnswer", "Answers the question that your submission is at, and returns the next one. An answer can't be changed. When Status is Finished, close your todo.", "survey", "addAnswer" },
                    { 1204, "CmdSkipAnswer", "Passes the question that your submission is at, when it isn't required, and returns the next one.", "survey", "skipAnswer" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1000);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1010);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1020);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1100);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1104);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1111);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1200);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1201);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1204);
        }
    }
}
