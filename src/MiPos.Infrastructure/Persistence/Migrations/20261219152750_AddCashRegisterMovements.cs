using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cash_register_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_register_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_type_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    reason = table.Column<string>(type: "varchar", nullable: false),
                    status = table.Column<string>(type: "varchar", nullable: false),
                    operation_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_register_movements", x => x.id);
                    table.UniqueConstraint("AK_cash_register_movements_id_business_id", x => new { x.id, x.business_id });
                    table.CheckConstraint("ck_cash_register_movements_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_cash_register_movements_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_cash_register_movements_cash_register_session_id",
                        columns: x => new { x.cash_register_session_id, x.business_id },
                        principalTable: "cash_register_sessions",
                        principalColumns: new[] { "id", "business_id" });
                    table.ForeignKey(
                        name: "fk_cash_register_movements_movement_type_id",
                        column: x => x.movement_type_id,
                        principalTable: "typologies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_cash_register_movements_user_id",
                        columns: x => new { x.user_id, x.business_id },
                        principalTable: "users",
                        principalColumns: new[] { "id", "business_id" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_cash_register_movements_business_id_cash_register_session_i~",
                table: "cash_register_movements",
                columns: new[] { "business_id", "cash_register_session_id", "operation_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_register_movements");
        }
    }
}
