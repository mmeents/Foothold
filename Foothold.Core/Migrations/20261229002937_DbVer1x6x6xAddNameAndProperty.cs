using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x6xAddNameAndProperty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 201, "CmdUpdateItemName", "Renames any item. A file or folder is renamed on disk too, and what is inside a folder follows. Doesn't move anything, and doesn't change the text of files that mention the old name: find those with searchContent.", "edit", "updateItemName" },
                    { 202, "CmdUpdateItemProperty", "Sets one of an item's properties, by the name getItem lists it under. Where the value comes from a list, such as a todo's Status, give the id. A wrong one is refused with the choices. Passwords can't be set.", "edit", "updateItemProperty" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 201);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 202);
        }
    }
}
