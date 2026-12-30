using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x14xSurveyPattern : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1500, "Survey Model", null, "SurveyModel", 1310, 1500 },
                    { 1520, "Pattern Model", null, "PatternModel", 1310, 1520 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 692314096L, "61", 10, 1500, "Status", 8, 60, 5 },
                    { 880981200L, "", 16, 1500, "RefItem", 10, null, 5 },
                    { 1028093126L, "1.0", 4, 1500, "Version", 6, null, 2 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1501, "Question Model", null, "QuestionModel", 1500, 1501 },
                    { 1505, "Submission Model", null, "SubmissionModel", 1500, 1505 },
                    { 1521, "Pattern Dimension Model", null, "PatternDimensionModel", 1520, 1521 },
                    { 1525, "Pattern Draw Model", null, "PatternDrawModel", 1520, 1525 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 140407039L, "", 4, 1505, "AddedBy", 10, null, 2 },
                    { 599790129L, "", 10, 1525, "ReplacedBy", 700008, 1525, 5 },
                    { 829488912L, "0", 10, 1525, "TodoItem", 700003, 1250, 5 },
                    { 860083873L, "", 10, 1505, "Survey", 2, 1500, 5 },
                    { 918099309L, "81", 10, 1505, "Status", 6, 80, 5 },
                    { 983166726L, "1", 2, 1501, "Required", 12, null, 3 },
                    { 1011968561L, "71", 10, 1501, "Type", 8, 70, 5 },
                    { 1086924545L, "", 10, 1505, "TodoItem", 9, 1250, 5 },
                    { 1103320808L, "51", 10, 1525, "DrawStatus", 700007, 50, 5 },
                    { 1626534579L, "", 12, 1501, "Question", 4, null, 2 },
                    { 1783120512L, "", 10, 1505, "WaitingOn", 8, 1501, 5 },
                    { 1875711889L, "", 4, 1525, "AddedBy", 700005, null, 2 },
                    { 2100123862L, "", 16, 1525, "Produced", 700009, null, 5 },
                    { 2115496559L, "", 4, 1501, "Number", 2, null, 2 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[,]
                {
                    { 1503, "Option Model", null, "OptionModel", 1501, 1503 },
                    { 1507, "Response Model", null, "ResponseModel", 1505, 1507 },
                    { 1523, "Pattern Option Model", null, "PatternOptionModel", 1521, 1523 }
                });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 253851803L, "", 4, 1503, "Code", 2, null, 2 },
                    { 742727802L, "", 10, 1503, "NextQuestion", 8, 1501, 5 },
                    { 743626038L, "", 10, 1507, "Option", 6, 1503, 5 },
                    { 869661800L, "", 4, 1507, "Number", 2, null, 2 },
                    { 1012435105L, "", 12, 1503, "Option", 4, null, 2 },
                    { 1018919846L, "0", 2, 1503, "EndsSurvey", 10, null, 3 },
                    { 1081332976L, "", 4, 1507, "AddedBy", 10, null, 2 },
                    { 1127531571L, "", 12, 1507, "Response", 7, null, 2 },
                    { 1292790861L, "", 3, 1503, "Score", 6, null, 5 },
                    { 1342852264L, "0", 3, 1523, "IssuedCount", 3, null, 5 },
                    { 2099275768L, "", 10, 1507, "Question", 4, 1501, 5 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 140407039L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 253851803L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 599790129L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 692314096L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 742727802L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 743626038L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 829488912L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 860083873L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 869661800L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 880981200L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 918099309L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 983166726L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1011968561L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1012435105L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1018919846L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1028093126L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1081332976L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1086924545L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1103320808L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1127531571L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1292790861L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1342852264L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1626534579L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1783120512L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1875711889L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 2099275768L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 2100123862L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 2115496559L);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1503);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1507);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1523);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1525);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1501);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1505);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1521);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1500);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1520);
        }
    }
}
