using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class InstancePortalTriggerVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "instance_portal_entrance");

            migrationBuilder.CreateTable(
                name: "instance_portal",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int(10) unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    worldId = table.Column<ushort>(type: "smallint(5) unsigned", nullable: true),
                    triggerVolumeId = table.Column<uint>(type: "int(10) unsigned", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_instance_portal", x => x.id);
                    table.ForeignKey(
                        name: "FK__instance_portal_triggerVolumeId__trigger_volume_id",
                        column: x => x.triggerVolumeId,
                        principalTable: "trigger_volume",
                        principalColumn: "id");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_instance_portal_triggerVolumeId",
                table: "instance_portal",
                column: "triggerVolumeId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "instance_portal");

            migrationBuilder.CreateTable(
                name: "instance_portal_entrance",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int(10) unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    worldId = table.Column<ushort>(type: "smallint(5) unsigned", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_instance_portal_entrance", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}
