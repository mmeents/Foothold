using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Foothold.Core.Migrations
{
    /// <inheritdoc />
    public partial class DbVer1x6x19xPdfTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 778,
                column: "Description",
                value: "Finds text inside files, and in the notes of other items, with the line numbers. Takes the text literally, as part of one line, and ignores case. Set inItemId to a project, folder, file or other item to look only there and below it, and nameContains to something like .cs. Pages by item: call again with start = Next until it is gone.");

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[] { 596679334L, "0", 2, 1300, "ParsePdfs", 7, null, 3 });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[] { 1600, "Pdf holds the details of a parsed pdf file, and its pages", null, "PdfModel", 1315, 1600 });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 658992904L, "", 4, 1600, "Sha256", 5, null, 2 },
                    { 683599998L, "", 4, 1600, "SourceUrl", 8, null, 2 },
                    { 1173983638L, "0", 3, 1600, "PageCount", 6, null, 5 },
                    { 1175799051L, "", 3, 1600, "Year", 9, null, 5 },
                    { 1779091474L, "", 16, 1600, "SourceDoc", 7, null, 5 },
                    { 2022660489L, "", 4, 1600, "Authors", 10, null, 2 }
                });

            migrationBuilder.InsertData(
                table: "ItemTypes",
                columns: new[] { "Id", "Description", "EditorId", "Name", "ParentTypeId", "Rank" },
                values: new object[] { 1601, "Pdf Page holds the text of one page as markdown", null, "PdfPageModel", 1600, 1601 });

            migrationBuilder.InsertData(
                table: "ItemPropertyDefaults",
                columns: new[] { "Id", "DefaultValue", "EditorTypeId", "ItemTypeId", "Key", "Rank", "ReferenceItemTypeId", "ValueDataTypeId" },
                values: new object[,]
                {
                    { 735978135L, "", 4, 1601, "Kind", 9, null, 2 },
                    { 838664404L, "", 16, 1601, "SourceDoc", 10, null, 5 },
                    { 1121157238L, "0", 3, 1601, "PictureCount", 8, null, 5 },
                    { 1419391040L, "", 12, 1601, "Notes", 7, null, 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 596679334L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 658992904L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 683599998L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 735978135L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 838664404L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1121157238L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1173983638L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1175799051L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1419391040L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 1779091474L);

            migrationBuilder.DeleteData(
                table: "ItemPropertyDefaults",
                keyColumn: "Id",
                keyValue: 2022660489L);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1601);

            migrationBuilder.DeleteData(
                table: "ItemTypes",
                keyColumn: "Id",
                keyValue: 1600);

            migrationBuilder.UpdateData(
                table: "CommandDefs",
                keyColumn: "Id",
                keyValue: 778,
                column: "Description",
                value: "Finds text inside files, and in the notes of other items, with the line numbers. Takes the text literally, as part of one line, and ignores case. Set inItemId to a project, folder or file to look only there, and nameContains to something like .cs. Pages by item: call again with start = Next until it is gone.");
        }
    }
}
