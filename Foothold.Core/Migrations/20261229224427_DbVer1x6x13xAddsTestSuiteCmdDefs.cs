using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x13xAddsTestSuiteCmdDefs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[] { 222, "CmdRunTests", "Builds the project of a test suite and runs its tests. Waits for the end, which can take a minute or more. Returns the counts with the failed tests or the build errors, and keeps the whole output in a test result below the suite. To find the suites use search with byType 1340.", "test", "runTests" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 222);
        }
    }
}
