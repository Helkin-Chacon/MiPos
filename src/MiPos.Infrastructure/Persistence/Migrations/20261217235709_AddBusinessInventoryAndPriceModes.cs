using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessInventoryAndPriceModes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_product_inventory_business_branch_product",
                table: "product_inventory");

            migrationBuilder.DropColumn(
                name: "inventory_enabled",
                table: "branches");

            migrationBuilder.AlterColumn<Guid>(
                name: "branch_id",
                table: "product_inventory",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "inventory_movements",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "inventory_mode",
                table: "businesses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "price_mode",
                table: "businesses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "product_branch_prices",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_branch_prices", x => new { x.business_id, x.product_id, x.branch_id });
                    table.ForeignKey(
                        name: "FK_product_branch_prices_branches_branch_id_business_id",
                        columns: x => new { x.branch_id, x.business_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "FK_product_branch_prices_products_product_id_business_id",
                        columns: x => new { x.product_id, x.business_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateIndex(
                name: "ux_product_inventory_business_branch_product",
                table: "product_inventory",
                columns: new[] { "business_id", "branch_id", "product_id" },
                unique: true,
                filter: "branch_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_product_inventory_business_product_shared",
                table: "product_inventory",
                columns: new[] { "business_id", "product_id" },
                unique: true,
                filter: "branch_id IS NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_movements_branch_id",
                table: "inventory_movements",
                columns: new[] { "branch_id", "business_id" },
                principalTable: "branches",
                principalColumns: new[] { "id", "business_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_inventory_movements_branch_id",
                table: "inventory_movements");

            migrationBuilder.DropTable(
                name: "product_branch_prices");

            migrationBuilder.DropIndex(
                name: "ux_product_inventory_business_branch_product",
                table: "product_inventory");

            migrationBuilder.DropIndex(
                name: "ux_product_inventory_business_product_shared",
                table: "product_inventory");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "inventory_movements");

            migrationBuilder.DropColumn(
                name: "inventory_mode",
                table: "businesses");

            migrationBuilder.DropColumn(
                name: "price_mode",
                table: "businesses");

            migrationBuilder.AlterColumn<Guid>(
                name: "branch_id",
                table: "product_inventory",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "inventory_enabled",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ux_product_inventory_business_branch_product",
                table: "product_inventory",
                columns: new[] { "business_id", "branch_id", "product_id" },
                unique: true);
        }
    }
}
