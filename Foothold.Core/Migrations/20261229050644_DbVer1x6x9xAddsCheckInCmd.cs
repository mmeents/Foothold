using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x9xAddsCheckInCmd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 911,
                column: "Description",
                value: "Explains how Foothold is organized and which tool to use.");

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[] { 100, "CmdCheckIn", "Start here with the id of the todo you were given. Returns your instructions and unlocks the tools you need for it. Until then every other tool is locked, except help. The tools lock again when you close the todo.", "todo", "checkIn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 100);

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 911,
                column: "Description",
                value: "Explains how Foothold is organized and which tool to use. Start here.");
        }
    }
}
