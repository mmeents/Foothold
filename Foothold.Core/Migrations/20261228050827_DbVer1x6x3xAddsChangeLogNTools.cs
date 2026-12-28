using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x3xAddsChangeLogNTools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChangeLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    CommandId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Before = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    After = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    BeforeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    AfterHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    ReviewedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangeLogs", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 200,
                column: "Description",
                value: "Reads any item by id: a file's text, a folder's contents, a todo, and its properties. Long items come in pages. Call again with startLine = NextLine or startNode = NextNode until they are gone. ContentHash is what the edit tools take as expectedHash.");

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 210, "CmdUpdateItemContent", "Overwrites all of a file's text. For anything smaller use replaceContent, which can't lose the rest of the file.", "edit", "updateItemContent" },
                    { 211, "CmdAppendItemContent", "Adds lines to the end of a file. Returns a new ContentHash for the next edit.", "edit", "appendItemContent" },
                    { 212, "CmdReplaceContent", "Replaces text in a file. oldText must match exactly one place, so include the lines around it if it repeats. Returns the changed lines and a new ContentHash for the next edit.", "edit", "replaceContent" },
                    { 214, "CmdDeleteItemContentLines", "Deletes lines startLine to endLine from a file, both included. Line numbers move with every edit, so read them again first if anything changed. Returns the lines around the gap and a new ContentHash.", "edit", "deleteItemContentLines" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLogs_CreatedUtc",
                table: "ChangeLogs",
                column: "CreatedUtc",
                filter: "[ReviewedUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLogs_ItemId_Id",
                table: "ChangeLogs",
                columns: new[] { "ItemId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLogs_SessionId_Id",
                table: "ChangeLogs",
                columns: new[] { "SessionId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChangeLogs");

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 210);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 211);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 212);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 214);

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 200,
                column: "Description",
                value: "Reads any item by id: a file's text, a folder's contents, a todo, and its properties. Long items come in pages. Call again with startLine = NextLine or startNode = NextNode until they are gone.");
        }
    }
}
