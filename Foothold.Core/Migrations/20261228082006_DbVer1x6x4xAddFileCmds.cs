using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x4xAddFileCmds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 210,
                column: "Description",
                value: "Overwrites all of an item's content. For anything smaller use replaceContent, which can't lose the rest of it.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 211,
                column: "Description",
                value: "Adds lines to the end of an item's content: a file, or the notes of any other item. Returns a new ContentHash for the next edit.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 212,
                column: "Description",
                value: "Replaces text in an item's content: a file, or the notes of any other item, such as a todo. oldText must match exactly one place, so include the lines around it if it repeats. Returns the changed lines and a new ContentHash for the next edit.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 214,
                column: "Description",
                value: "Deletes lines startLine to endLine from an item's content, both included. Line numbers move with every edit, so read them again first if anything changed. Returns the lines around the gap and a new ContentHash.");

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 744, "CmdAddFile", "Makes a new file with its text, in a project folder or a folder inside one. Never overwrites: for a file that exists use the edit tools. Returns the new item's id and the ContentHash for its first edit.", "edit", "addFile" },
                    { 755, "CmdAddFolder", "Makes a new folder in a project folder or a folder inside one. Returns its id, which addFile takes as parentId.", "edit", "addFolder" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 744);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 755);

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 210,
                column: "Description",
                value: "Overwrites all of a file's text. For anything smaller use replaceContent, which can't lose the rest of the file.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 211,
                column: "Description",
                value: "Adds lines to the end of a file. Returns a new ContentHash for the next edit.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 212,
                column: "Description",
                value: "Replaces text in a file. oldText must match exactly one place, so include the lines around it if it repeats. Returns the changed lines and a new ContentHash for the next edit.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 214,
                column: "Description",
                value: "Deletes lines startLine to endLine from a file, both included. Line numbers move with every edit, so read them again first if anything changed. Returns the lines around the gap and a new ContentHash.");
        }
    }
}
