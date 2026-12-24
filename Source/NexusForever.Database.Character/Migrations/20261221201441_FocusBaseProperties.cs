using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NexusForever.Database.Character.Migrations
{
    /// <inheritdoc />
    public partial class FocusBaseProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "property_base",
                columns: new[] { "property", "subtype", "type", "note", "value" },
                values: new object[,]
                {
                    { 5u, 3u, 1u, "Class - Esper - Base Focus Pool", 1000f },
                    { 107u, 3u, 1u, "Class - Esper - Base Focus Recovery In Combat", 0.005f },
                    { 108u, 3u, 1u, "Class - Esper - Base Focus Recovery Out of Combat", 0.02f },
                    { 5u, 4u, 1u, "Class - Medic - Base Focus Pool", 1000f },
                    { 107u, 4u, 1u, "Class - Medic - Base Focus Recovery In Combat", 0.005f },
                    { 108u, 4u, 1u, "Class - Medic - Base Focus Recovery Out of Combat", 0.02f },
                    { 5u, 7u, 1u, "Class - Spellslinger - Base Focus Pool", 1000f },
                    { 107u, 7u, 1u, "Class - Spellslinger - Base Focus Recovery In Combat", 0.005f },
                    { 108u, 7u, 1u, "Class - Spellslinger - Base Focus Recovery Out of Combat", 0.02f }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 5u, 3u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 107u, 3u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 108u, 3u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 5u, 4u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 107u, 4u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 108u, 4u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 5u, 7u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 107u, 7u, 1u });

            migrationBuilder.DeleteData(
                table: "property_base",
                keyColumns: new[] { "property", "subtype", "type" },
                keyValues: new object[] { 108u, 7u, 1u });
        }
    }
}
