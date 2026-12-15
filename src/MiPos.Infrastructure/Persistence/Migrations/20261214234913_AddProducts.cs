using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_categories_id_business_id",
                table: "categories");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_categories_id_business_id",
                table: "categories",
                columns: new[] { "id", "business_id" });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    barcode = table.Column<string>(type: "varchar", nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_type_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "varchar", nullable: false),
                    description = table.Column<string>(type: "varchar", nullable: true),
                    image_path = table.Column<string>(type: "varchar", nullable: true),
                    unit_of_measure_id = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    tracks_inventory = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_sellable = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    tax_code = table.Column<string>(type: "varchar", nullable: true),
                    tax_rate = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    code = table.Column<string>(type: "varchar", nullable: true),
                    sku = table.Column<string>(type: "varchar", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => x.id);
                    table.ForeignKey(
                        name: "fk_products_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_products_category_id",
                        columns: x => new { x.category_id, x.business_id },
                        principalTable: "categories",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_products_product_type_id",
                        column: x => x.product_type_id,
                        principalTable: "typologies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_products_unit_of_measure_id",
                        column: x => x.unit_of_measure_id,
                        principalTable: "typologies",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_products_id_business_id",
                table: "products",
                columns: new[] { "id", "business_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_products_business_id_barcode",
                table: "products",
                columns: new[] { "business_id", "barcode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_products_business_id_code",
                table: "products",
                columns: new[] { "business_id", "code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_categories_id_business_id",
                table: "categories");

            migrationBuilder.CreateIndex(
                name: "IX_categories_id_business_id",
                table: "categories",
                columns: new[] { "id", "business_id" },
                unique: true);
        }
    }
}
