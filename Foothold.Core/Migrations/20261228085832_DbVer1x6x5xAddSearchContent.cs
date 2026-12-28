using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x5xAddSearchContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 777,
                column: "Description",
                value: "Finds items by part of their name, by type, or both: files, folders, desks, todos. Total says how many matched. Call again with start = Next until it is gone. For text inside files use searchContent.");

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[] { 778, "CmdSearchContent", "Finds text inside files, and in the notes of other items, with the line numbers. Takes the text literally, as part of one line, and ignores case. Set inItemId to a project, folder or file to look only there, and nameContains to something like .cs. Pages by item: call again with start = Next until it is gone.", "query", "searchContent" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 778);

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 777,
                column: "Description",
                value: "Finds items by part of their name, by type, or both: files, folders, desks, todos. Total says how many matched. Call again with start = Next until it is gone.");
        }
    }
}
