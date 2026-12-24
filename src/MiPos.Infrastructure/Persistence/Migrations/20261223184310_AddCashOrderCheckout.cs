using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashOrderCheckout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "closed_at",
                table: "orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "closed_by_user_id",
                table: "orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "payment_methods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "varchar", nullable: false),
                    name = table.Column<string>(type: "varchar", nullable: false),
                    affects_cash_register = table.Column<bool>(type: "boolean", nullable: false),
                    requires_reference = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_methods", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sales",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cash_register_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "varchar", nullable: false),
                    series = table.Column<string>(type: "varchar", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    status = table.Column<string>(type: "varchar", nullable: false),
                    payment_terms = table.Column<string>(type: "varchar", nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    operation_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales", x => x.id);
                    table.UniqueConstraint("AK_sales_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_sales_branch_id",
                        columns: x => new { x.branch_id, x.business_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_sales_cash_register_session_id",
                        columns: x => new { x.cash_register_session_id, x.business_id },
                        principalTable: "cash_register_sessions",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_sales_order_id",
                        columns: x => new { x.order_id, x.business_id, x.branch_id },
                        principalTable: "orders",
                        principalColumns: new[] { "id", "business_id", "branch_id" });
                    table.ForeignKey(
                        name: "fk_sales_user_id",
                        columns: x => new { x.user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateTable(
                name: "business_payment_methods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_business_payment_methods", x => x.id);
                    table.UniqueConstraint("AK_business_payment_methods_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_business_payment_methods_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_business_payment_methods_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_methods",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "sale_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    line_number = table.Column<int>(type: "integer", nullable: false),
                    barcode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    item_name = table.Column<string>(type: "varchar", nullable: false),
                    unit_of_measure_code = table.Column<string>(type: "varchar", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    line_subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    line_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    combo_components_snapshot = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_items", x => x.id);
                    table.UniqueConstraint("AK_sale_items_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_sale_items_order_item_id",
                        columns: x => new { x.order_item_id, x.business_id },
                        principalTable: "order_items",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_sale_items_product_id",
                        columns: x => new { x.product_id, x.business_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_sale_items_sale_id",
                        columns: x => new { x.sale_id, x.business_id },
                        principalTable: "sales",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_payment_method_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_register_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "varchar", nullable: false),
                    status = table.Column<string>(type: "varchar", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    amount_tendered = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    change_given = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    payment_method_code_snapshot = table.Column<string>(type: "varchar", nullable: false),
                    payment_method_name_snapshot = table.Column<string>(type: "varchar", nullable: false),
                    affects_cash_register_snapshot = table.Column<bool>(type: "boolean", nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    operation_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.id);
                    table.UniqueConstraint("AK_payments_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_payments_business_payment_method_id",
                        columns: x => new { x.business_payment_method_id, x.business_id },
                        principalTable: "business_payment_methods",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_payments_cash_register_session_id",
                        columns: x => new { x.cash_register_session_id, x.business_id },
                        principalTable: "cash_register_sessions",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_payments_sale_id",
                        columns: x => new { x.sale_id, x.business_id },
                        principalTable: "sales",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_payments_user_id",
                        columns: x => new { x.user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.InsertData(
                table: "payment_methods",
                columns: new[] { "id", "affects_cash_register", "code", "is_active", "name", "requires_reference" },
                values: new object[] { new Guid("73b716bf-2be6-4d69-a121-d614e4286380"), true, "CASH", true, "Efectivo", false });

            migrationBuilder.CreateIndex(
                name: "IX_business_payment_methods_business_id_payment_method_id",
                table: "business_payment_methods",
                columns: new[] { "business_id", "payment_method_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_code",
                table: "payment_methods",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_business_id_cash_register_session_id",
                table: "payments",
                columns: new[] { "business_id", "cash_register_session_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sale_items_business_id_sale_id_line_number",
                table: "sale_items",
                columns: new[] { "business_id", "sale_id", "line_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_business_id_cash_register_session_id",
                table: "sales",
                columns: new[] { "business_id", "cash_register_session_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_business_id_series_number",
                table: "sales",
                columns: new[] { "business_id", "series", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_sales_business_order",
                table: "sales",
                columns: new[] { "business_id", "order_id" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO business_payment_methods
                    (id, business_id, payment_method_id, is_active, created_at, updated_at, version)
                SELECT gen_random_uuid(), b.id, m.id, true, now(), now(), 1
                FROM businesses b
                CROSS JOIN payment_methods m
                WHERE b.deleted_at IS NULL AND m.code = 'CASH';
                """);

            migrationBuilder.AddForeignKey(
                name: "fk_orders_closed_by_user_id",
                table: "orders",
                columns: new[] { "closed_by_user_id", "business_id" },
                principalTable: "users",
                principalColumns: new[] { "id", "business_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_orders_closed_by_user_id",
                table: "orders");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "sale_items");

            migrationBuilder.DropTable(
                name: "business_payment_methods");

            migrationBuilder.DropTable(
                name: "sales");

            migrationBuilder.DropTable(
                name: "payment_methods");

            migrationBuilder.DropColumn(
                name: "closed_at",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "closed_by_user_id",
                table: "orders");
        }
    }
}
