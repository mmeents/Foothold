using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x17xAddsDeskDefs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 500, "CmdAddWorkGroup", "Makes a new work group, which is a folder for desks, inside another work group. To find those use search with byType 1240.", "management", "addWorkGroup" },
                    { 503, "CmdAddDeskRole", "Makes a new desk role, without any tools. Only the owner can choose those, in the app. To find the folder for it use search with byType 1020.", "management", "addDeskRole" },
                    { 505, "CmdAddDesk", "Makes a new desk in a work group. It starts without a role, and not enabled. Only the owner can set its DeskRole, in the app. Set the rest with updateItemProperty, such as Operator, SysPrompt and OnSuccessTo.", "management", "addDesk" },
                    { 509, "CmdAddTodo", "Puts a new todo on a desk. It can't be started until it is marked ready, with setTodoReady or by the owner. To find the desks use search with byType 1245.", "management", "addTodo" },
                    { 529, "CmdSetTodoReady", "Marks a todo ready, so that its desk can start on it. Do this last, when the todo says all that it has to. Only for a desk that is Enabled. On any other the owner does it, in the app.", "management", "setTodoReady" },
                    { 600, "CmdAddTeam", "Makes a new team, which is a folder for team members, inside another team. To find those use search with byType 1010.", "management", "addTeam" },
                    { 611, "CmdAddTeamMember", "Adds a member to a team. Set its Presence to a model with updateItemProperty. After that it can be the Operator of a desk.", "management", "addTeamMember" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 500);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 503);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 505);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 509);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 529);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 600);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 611);
        }
    }
}
