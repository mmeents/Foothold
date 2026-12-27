using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x5x2xTestInduced : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1010,
                columns: new[] { "Description", "ParentTypeId" },
                values: new object[] { "Folder of Team Members", 1030 });

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1015,
                column: "Description",
                value: "A Member that sits at a Desk.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1020,
                columns: new[] { "Description", "ParentTypeId" },
                values: new object[] { "Folder of Roles for a Desk", 1030 });

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1025,
                column: "Description",
                value: "Role for a Desk");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1100,
                column: "Description",
                value: "Folder of Gateways Interfaces, the machine sink.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1110,
                column: "Description",
                value: "App UI Gateway Interface Plug-In");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1115,
                column: "Description",
                value: "App UI User from machines perspective.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1120,
                column: "Description",
                value: "Lm Studio Gateway Interface Plug-In");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1125,
                column: "Description",
                value: "Lm Studio Model as detected from the gateway.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1130,
                column: "Description",
                value: "Claude Gateway Interface Plug-In");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1135,
                column: "Description",
                value: "Claude Model as Manual dup and update.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1140,
                column: "Description",
                value: "Grok Gateway Interface Plug-In");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1145,
                column: "Description",
                value: "Grok Model as detected from the gateway.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1200,
                column: "Description",
                value: "Folder to hold Credentials");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1201,
                column: "Description",
                value: "GitHub Credential supporting PAT tokens for the GitHub API access");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1240,
                column: "Description",
                value: "Folder of desks.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1243,
                column: "Description",
                value: "Special Human operated, Stopping Desk");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1245,
                column: "Description",
                value: "Agents Desk provides system prompt and tool suggestions, becomes an operation when it contains a ready Todo child");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1250,
                column: "Description",
                value: "Has ready status, Provides the user prompt and reference to lookup. It becomes the Id of the operator and required to sign their work.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1255,
                column: "Description",
                value: "Recorded outcome of the Todo attempt from the agent and desk.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1310,
                column: "Description",
                value: "Relative Folder within a Project Folder");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1315,
                column: "Description",
                value: "Relative File within a Relative Folder");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1010,
                columns: new[] { "Description", "ParentTypeId" },
                values: new object[] { "Team of operators folder", 1000 });

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1015,
                column: "Description",
                value: "a team member that sits at a desk.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1020,
                columns: new[] { "Description", "ParentTypeId" },
                values: new object[] { "Desk roles folder", 1000 });

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1025,
                column: "Description",
                value: "Desk role");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1100,
                column: "Description",
                value: "A machines gateways folder");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1110,
                column: "Description",
                value: "The Human via App UI Gateway");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1115,
                column: "Description",
                value: "App Users Presence");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1120,
                column: "Description",
                value: "Lm Studio Gateway");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1125,
                column: "Description",
                value: "Specific Lm Studio Model");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1130,
                column: "Description",
                value: "Claude Gateway");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1135,
                column: "Description",
                value: "Claude Model");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1140,
                column: "Description",
                value: "Grok Gateway");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1145,
                column: "Description",
                value: "Grok Model");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1200,
                column: "Description",
                value: "Org Credential Store");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1201,
                column: "Description",
                value: "GitHub Credential");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1240,
                column: "Description",
                value: "Work Group is a set of desks.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1243,
                column: "Description",
                value: "Stopping, Log Desk");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1245,
                column: "Description",
                value: "Agents Desk provides system prompt and tool suggestions.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1250,
                column: "Description",
                value: "Todo is the charge to complete a task. provides the user prompt.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1255,
                column: "Description",
                value: "Todo attempt is the results of the desk agents work.");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1310,
                column: "Description",
                value: "Relative Folder");

            migrationBuilder.UpdateData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1315,
                column: "Description",
                value: "Relative File");
        }
    }
}
