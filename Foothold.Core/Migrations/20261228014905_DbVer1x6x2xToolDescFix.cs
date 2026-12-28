using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x2xToolDescFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 311,
                column: "Description",
                value: "Lists item types, not items. 0 lists the lookup groups and the tree types with how many items each has. A group's id lists its values, such as the todo statuses. For the items of a type use search with byType.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 777,
                column: "Description",
                value: "Finds items by part of their name, by type, or both: files, folders, desks, todos. Total says how many matched. Call again with start = Next until it is gone.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 311,
                column: "Description",
                value: "Reads any item type by itemTypeId; 2 modes lookups and items of type. use 0 is list the lookup types. Pass a type > OrganizationModel are tree view types, passing a tree view type returns items id and name of matching items.");

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 777,
                column: "Description",
                value: "Finds items by part of their name: files, folders, desks, todos. Total says how many matched.");
        }
    }
}
