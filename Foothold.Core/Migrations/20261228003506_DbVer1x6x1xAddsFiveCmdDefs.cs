using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x1xAddsFiveCmdDefs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 200, "CmdGetItem", "Reads any item by id: a file's text, a folder's contents, a todo, and its properties. Long items come in pages. Call again with startLine = NextLine or startNode = NextNode until they are gone.", "query", "getItem" },
                    { 311, "CmdGetItemType", "Reads any item type by itemTypeId; 2 modes lookups and items of type. use 0 is list the lookup types. Pass a type > OrganizationModel are tree view types, passing a tree view type returns items id and name of matching items.", "query", "getItemTypes" },
                    { 411, "CmdListProjects", "Lists the project folders on every machine, with their ids.", "query", "listProjects" },
                    { 777, "CmdSearch", "Finds items by part of their name: files, folders, desks, todos. Total says how many matched.", "query", "search" },
                    { 911, "CmdHelp", "Explains how Foothold is organized and which tool to use. Start here.", "query", "help" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 200);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 311);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 411);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 777);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 911);

            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[] { 11, "CmdHelp", "Displays help information", "query", "help" });
        }
    }
}
