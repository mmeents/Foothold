using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x12xAddsTestSuiteEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[] { 1340, "A test suite is a collection of tests that can be run together.", null, "TestSuiteModel", 1310, 1340 });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 1856489307L, "", 4, 1340, "Filter", 2, null, 2 },
                    { 2107035357L, "60", 3, 1340, "TimeoutSec", 4, null, 5 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[] { 1345, "The result of a test suite execution.", null, "TestResultModel", 1340, 1345 });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 379518625L, "0", 3, 1345, "FailedCount", 6, null, 5 },
                    { 451762971L, "0", 3, 1345, "PassedCount", 5, null, 5 },
                    { 584929490L, "0", 3, 1345, "SkippedCount", 7, null, 5 },
                    { 680042527L, "", 4, 1345, "Duration", 4, null, 2 },
                    { 856042435L, "", 4, 1345, "ExitCode", 3, null, 2 },
                    { 1293795250L, "", 4, 1345, "CommitSha", 1, null, 2 },
                    { 2090966654L, "91", 10, 1345, "Status", 2, 90, 5 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 379518625L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 451762971L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 584929490L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 680042527L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 856042435L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1293795250L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1856489307L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 2090966654L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 2107035357L);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1345);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1340);
        }
    }
}
