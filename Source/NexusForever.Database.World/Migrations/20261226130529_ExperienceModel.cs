using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class ExperienceModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "experience_base",
                columns: table => new
                {
                    level = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    @base = table.Column<float>(name: "base", type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.level);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "experience_differential",
                columns: table => new
                {
                    differential = table.Column<int>(type: "int(10)", nullable: false),
                    multiplier = table.Column<float>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.differential);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "experience_base",
                columns: new[] { "level", "base" },
                values: new object[,]
                {
                    { 1u, 38f },
                    { 2u, 40f },
                    { 3u, 45f },
                    { 4u, 51f },
                    { 5u, 60f },
                    { 6u, 86f },
                    { 7u, 98f },
                    { 8u, 113f },
                    { 9u, 131f },
                    { 10u, 150f },
                    { 11u, 172f },
                    { 12u, 195f },
                    { 13u, 221f },
                    { 14u, 248f },
                    { 15u, 278f },
                    { 16u, 311f },
                    { 17u, 345f },
                    { 18u, 382f },
                    { 19u, 420f },
                    { 20u, 461f },
                    { 21u, 503f },
                    { 22u, 548f },
                    { 23u, 596f },
                    { 24u, 645f },
                    { 25u, 751f },
                    { 26u, 869f },
                    { 27u, 1003f },
                    { 28u, 1149f },
                    { 29u, 1314f },
                    { 30u, 1495f },
                    { 31u, 1694f },
                    { 32u, 1913f },
                    { 33u, 2155f },
                    { 34u, 2415f },
                    { 35u, 2701f },
                    { 36u, 3012f },
                    { 37u, 3349f },
                    { 38u, 3502f },
                    { 39u, 3668f },
                    { 40u, 3839f },
                    { 41u, 4022f },
                    { 42u, 4214f },
                    { 43u, 4415f },
                    { 44u, 4624f },
                    { 45u, 4846f },
                    { 46u, 5073f },
                    { 47u, 5313f },
                    { 48u, 5561f },
                    { 49u, 5820f },
                    { 50u, 6078f }
                });

            migrationBuilder.InsertData(
                table: "experience_differential",
                columns: new[] { "differential", "multiplier" },
                values: new object[,]
                {
                    { -4, 0f },
                    { -3, 0.5f },
                    { -2, 0.7f },
                    { -1, 0.9f },
                    { 0, 1f },
                    { 1, 1.02f },
                    { 2, 1.04f },
                    { 3, 1.07f },
                    { 4, 1.1f }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "experience_base");

            migrationBuilder.DropTable(
                name: "experience_differential");
        }
    }
}
