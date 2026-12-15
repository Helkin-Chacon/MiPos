using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComboComponents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_products_id_business_id",
                table: "products");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_products_id_business_id",
                table: "products",
                columns: new[] { "id", "business_id" });

            migrationBuilder.CreateTable(
                name: "combo_components",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    combo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_combo_components", x => x.id);
                    table.CheckConstraint("ck_combo_components_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_combo_components_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_combo_components_combo_id",
                        columns: x => new { x.combo_id, x.business_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_combo_components_product_id",
                        columns: x => new { x.product_id, x.business_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_combo_components_business_id_combo_id_product_id",
                table: "combo_components",
                columns: new[] { "business_id", "combo_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_combo_components_id_business_id",
                table: "combo_components",
                columns: new[] { "id", "business_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "combo_components");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_products_id_business_id",
                table: "products");

            migrationBuilder.CreateIndex(
                name: "IX_products_id_business_id",
                table: "products",
                columns: new[] { "id", "business_id" },
                unique: true);
        }
    }
}
