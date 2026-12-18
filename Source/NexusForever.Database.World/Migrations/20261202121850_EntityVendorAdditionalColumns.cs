using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class EntityVendorAdditionalColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<ulong>(
                name: "circuitData",
                table: "entity_vendor_item",
                type: "bigint(20) unsigned",
                nullable: false,
                defaultValue: 0ul);

            migrationBuilder.AddColumn<uint>(
                name: "exchangeRate",
                table: "entity_vendor_item",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "flags",
                table: "entity_vendor_item",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "glyphData",
                table: "entity_vendor_item",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<byte>(
                name: "itemType",
                table: "entity_vendor_item",
                type: "tinyint(3) unsigned",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<uint>(
                name: "preqrequisiteId",
                table: "entity_vendor_item",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "rewardOption",
                table: "entity_vendor_item",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "stockCount",
                table: "entity_vendor_item",
                type: "int(10) unsigned",
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "circuitData",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "exchangeRate",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "flags",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "glyphData",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "itemType",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "preqrequisiteId",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "rewardOption",
                table: "entity_vendor_item");

            migrationBuilder.DropColumn(
                name: "stockCount",
                table: "entity_vendor_item");
        }
    }
}
