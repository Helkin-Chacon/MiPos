using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    public partial class AddBranchPosSettings : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "allow_delivery_fee_override",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "default_delivery_fee",
                table: "branches",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "delivery_enabled",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "dine_in_enabled",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "packaging_charge_amount",
                table: "branches",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "packaging_charge_enabled",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "packaging_charge_mode",
                table: "branches",
                type: "varchar",
                nullable: false,
                defaultValue: "PER_TAKEAWAY_UNIT");

            migrationBuilder.AddColumn<bool>(
                name: "takeaway_enabled",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_branches_packaging_charge_mode",
                table: "branches",
                sql: "packaging_charge_mode IN ('PER_ORDER', 'PER_TAKEAWAY_UNIT')");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_branches_packaging_charge_mode",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "allow_delivery_fee_override",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "default_delivery_fee",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "delivery_enabled",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "dine_in_enabled",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "packaging_charge_amount",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "packaging_charge_enabled",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "packaging_charge_mode",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "takeaway_enabled",
                table: "branches");
        }
    }
}
