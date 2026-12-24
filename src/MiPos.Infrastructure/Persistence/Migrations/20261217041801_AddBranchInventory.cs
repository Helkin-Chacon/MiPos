using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_users_id_business_id",
                table: "users",
                columns: new[] { "id", "business_id" });

            migrationBuilder.CreateTable(
                name: "product_inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tracks_inventory = table.Column<bool>(type: "boolean", nullable: false),
                    current_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    reserved_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    minimum_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_inventory", x => x.id);
                    table.UniqueConstraint("AK_product_inventory_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_product_inventory_branch_id",
                        columns: x => new { x.branch_id, x.business_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_product_inventory_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_product_inventory_product_id",
                        columns: x => new { x.product_id, x.business_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateTable(
                name: "inventory_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_inventory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_type_id = table.Column<int>(type: "integer", nullable: false),
                    quantity_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    previous_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    resulting_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    operation_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "varchar", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_movements", x => x.id);
                    table.ForeignKey(
                        name: "fk_inventory_movements_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_inventory_movements_movement_type_id",
                        column: x => x.movement_type_id,
                        principalTable: "typologies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_inventory_movements_product_inventory_id",
                        columns: x => new { x.product_inventory_id, x.business_id },
                        principalTable: "product_inventory",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_inventory_movements_user_id",
                        columns: x => new { x.user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_movements_business_id_product_inventory_id_operat~",
                table: "inventory_movements",
                columns: new[] { "business_id", "product_inventory_id", "operation_at" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_movements_id_business_id",
                table: "inventory_movements",
                columns: new[] { "id", "business_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_product_inventory_business_branch_product",
                table: "product_inventory",
                columns: new[] { "business_id", "branch_id", "product_id" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO product_inventory (id, business_id, product_id, branch_id, tracks_inventory)
                SELECT gen_random_uuid(), product.business_id, product.id, branch.id, true
                FROM products AS product
                JOIN branches AS branch ON branch.business_id = product.business_id
                WHERE product.tracks_inventory AND product.deleted_at IS NULL AND branch.deleted_at IS NULL;
                """);

            migrationBuilder.DropColumn(
                name: "tracks_inventory",
                table: "products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "tracks_inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE products AS product
                SET tracks_inventory = true
                WHERE EXISTS (
                    SELECT 1 FROM product_inventory AS inventory
                    WHERE inventory.product_id = product.id AND inventory.business_id = product.business_id
                        AND inventory.tracks_inventory
                );
                """);

            migrationBuilder.DropTable(
                name: "inventory_movements");

            migrationBuilder.DropTable(
                name: "product_inventory");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_users_id_business_id",
                table: "users");
        }
    }
}
