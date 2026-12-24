using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterOpening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cash_registers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "varchar", nullable: false),
                    name = table.Column<string>(type: "varchar", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_registers", x => x.id);
                    table.UniqueConstraint("AK_cash_registers_id_business_id", x => new { x.id, x.business_id });
                    table.ForeignKey(
                        name: "fk_cash_registers_branch_id",
                        columns: x => new { x.branch_id, x.business_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_cash_registers_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "cash_register_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_register_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opened_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    responsible_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "varchar", nullable: false),
                    opening_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    opened_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_register_sessions", x => x.id);
                    table.UniqueConstraint("AK_cash_register_sessions_id_business_id", x => new { x.id, x.business_id });
                    table.CheckConstraint("ck_cash_register_sessions_opening_amount", "opening_amount >= 0");
                    table.CheckConstraint("ck_cash_register_sessions_status", "status IN ('OPEN', 'CLOSED')");
                    table.ForeignKey(
                        name: "fk_cash_register_sessions_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_cash_register_sessions_cash_register_id",
                        columns: x => new { x.cash_register_id, x.business_id },
                        principalTable: "cash_registers",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_cash_register_sessions_opened_by_user_id",
                        columns: x => new { x.opened_by_user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_cash_register_sessions_responsible_user_id",
                        columns: x => new { x.responsible_user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateIndex(
                name: "ux_cash_register_sessions_open_register",
                table: "cash_register_sessions",
                column: "cash_register_id",
                unique: true,
                filter: "status = 'OPEN'");

            migrationBuilder.CreateIndex(
                name: "ux_cash_registers_business_branch_code",
                table: "cash_registers",
                columns: new[] { "business_id", "branch_id", "code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_register_sessions");

            migrationBuilder.DropTable(
                name: "cash_registers");
        }
    }
}
