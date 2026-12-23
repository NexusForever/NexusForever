using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class TriggerVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "trigger_volume",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int(10) unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    description = table.Column<string>(type: "varchar(512)", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "trigger_volume_bound",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int(10) unsigned", nullable: false),
                    index = table.Column<byte>(type: "tinyint(3) unsigned", nullable: false),
                    type = table.Column<byte>(type: "tinyint(3) unsigned", nullable: false),
                    worldId = table.Column<ushort>(type: "smallint(5) unsigned", nullable: false),
                    minX = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    minY = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    minZ = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    maxX = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    maxY = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    maxZ = table.Column<float>(type: "float", nullable: false, defaultValue: 0f),
                    radius = table.Column<float>(type: "float", nullable: false, defaultValue: 0f)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => new { x.id, x.index });
                    table.ForeignKey(
                        name: "FK__trigger_volume_bound_id__trigger_volume_id",
                        column: x => x.id,
                        principalTable: "trigger_volume",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trigger_volume_bound");

            migrationBuilder.DropTable(
                name: "trigger_volume");
        }
    }
}
