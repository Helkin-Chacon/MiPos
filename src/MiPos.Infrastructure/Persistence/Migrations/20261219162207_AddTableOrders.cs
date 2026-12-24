using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTableOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_table_id = table.Column<Guid>(type: "uuid", nullable: true),
                    order_type_id = table.Column<int>(type: "integer", nullable: false),
                    opened_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    status = table.Column<string>(type: "varchar", nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    opened_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orders", x => x.id);
                    table.UniqueConstraint("AK_orders_id_business_id", x => new { x.id, x.business_id });
                    table.UniqueConstraint("AK_orders_id_business_id_branch_id", x => new { x.id, x.business_id, x.branch_id });
                    table.ForeignKey(
                        name: "fk_orders_branch_id",
                        columns: x => new { x.branch_id, x.business_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_orders_opened_by_user_id",
                        columns: x => new { x.opened_by_user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_orders_order_type_id",
                        column: x => x.order_type_id,
                        principalTable: "typologies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_orders_restaurant_table_id",
                        columns: x => new { x.restaurant_table_id, x.business_id, x.branch_id },
                        principalTable: "restaurant_tables",
                        principalColumns: new[] { "id", "business_id", "branch_id" });
                });

            migrationBuilder.CreateTable(
                name: "order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_number = table.Column<int>(type: "integer", nullable: false),
                    barcode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    item_name = table.Column<string>(type: "varchar", nullable: false),
                    unit_of_measure_code = table.Column<string>(type: "varchar", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    line_subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    line_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    combo_components_snapshot = table.Column<string>(type: "jsonb", nullable: true),
                    status = table.Column<string>(type: "varchar", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_items", x => x.id);
                    table.UniqueConstraint("AK_order_items_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_order_items_order_id",
                        columns: x => new { x.order_id, x.business_id },
                        principalTable: "orders",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_order_items_product_id",
                        columns: x => new { x.product_id, x.business_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_order_items_user_id",
                        columns: x => new { x.user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_order_items_business_id_order_id_line_number",
                table: "order_items",
                columns: new[] { "business_id", "order_id", "line_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_business_id_branch_id_number",
                table: "orders",
                columns: new[] { "business_id", "branch_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_orders_open_table",
                table: "orders",
                columns: new[] { "business_id", "branch_id", "restaurant_table_id" },
                unique: true,
                filter: "status = 'OPEN' AND restaurant_table_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_items");

            migrationBuilder.DropTable(
                name: "orders");
        }
    }
}
