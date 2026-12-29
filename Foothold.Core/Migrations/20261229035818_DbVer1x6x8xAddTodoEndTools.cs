using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x8xAddTodoEndTools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CommandDefs",
                columns: new[] { "Id", "Code", "Description", "Group", "McpCode" },
                values: new object[,]
                {
                    { 401, "CmdReviewPass", "For a review: closes the todo you are working on as approved, and sends the original request on to the next desk with your notes.", "todo", "reviewPass" },
                    { 403, "CmdRejectTodo", "Closes the todo you are working on because it can't be done as asked, and sends it back with your reason. Say what is missing or wrong, so that it can be fixed.", "todo", "rejectTodo" },
                    { 404, "CmdReviewFail", "For a review: closes the todo you are working on as not approved, and sends the original request back with your notes and what has to change.", "todo", "reviewFail" },
                    { 420, "CmdCompleteTodo", "Closes the todo you are working on as done, and sends a new one with your note to the next desk. Call it once, when all the work is finished. Give producedItemId if you made one item that the next desk should work on.", "todo", "completeTodo" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 401);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 403);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 404);

            migrationBuilder.DeleteData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 420);
        }
    }
}
