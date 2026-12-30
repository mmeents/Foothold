using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x16xPatternMcpCmds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1111,
                column: "Description",
                value: "Counts the answers of a closed survey: per question and option, by which model, with the texts and scores. While a survey is open it shows all the questions, but only your own answers.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1201,
                column: "Description",
                value: "Answers the question that your submission is at, and returns the next one. An answer can't be changed. When Status is Finished, that was the last question.");

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 300, "CmdAddPattern", "Starts a new pattern, in the organization, a project folder or a folder inside one. A pattern has dimensions with options, and every draw takes one option of each.", "pattern", "addPattern" },
                    { 303, "CmdAddPatDimension", "Adds a dimension to a pattern, with its options. Every dimension needs at least one option before you can draw.", "pattern", "addPatDimension" },
                    { 305, "CmdAddPatDimOption", "Adds one more option to a dimension of a pattern.", "pattern", "addPatDimOption" },
                    { 321, "CmdGetNextDraw", "Draws from a pattern: returns one option of every dimension, to work with. Options that came up least go first. Each call makes a new draw, so call it once for each thing that you make.", "pattern", "getNextDraw" },
                    { 369, "CmdAcceptDraw", "Accepts a draw, and keeps with it which item was made from it.", "pattern", "acceptDraw" },
                    { 386, "CmdRejectDraw", "Rejects a draw whose values don't work together, and returns a new one in its place.", "pattern", "rejectDraw" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 300);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 303);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 305);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 321);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 369);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 386);

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1111,
                column: "Description",
                value: "Counts the answers of a survey: per question and option, by which model, with the texts and scores. Works while it is open too, and says so with Partial.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 1201,
                column: "Description",
                value: "Answers the question that your submission is at, and returns the next one. An answer can't be changed. When Status is Finished, close your todo.");
        }
    }
}
