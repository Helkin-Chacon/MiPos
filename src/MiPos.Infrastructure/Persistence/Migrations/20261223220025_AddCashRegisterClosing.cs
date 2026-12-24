using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterClosing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "closed_at",
                table: "cash_register_sessions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "closed_by_user_id",
                table: "cash_register_sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "closing_difference",
                table: "cash_register_sessions",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "closing_summary_snapshot",
                table: "cash_register_sessions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "declared_closing_amount",
                table: "cash_register_sessions",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "expected_closing_amount",
                table: "cash_register_sessions",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "cash_register_sessions",
                type: "varchar",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "fk_cash_register_sessions_closed_by_user_id",
                table: "cash_register_sessions",
                columns: new[] { "closed_by_user_id", "business_id" },
                principalTable: "users",
                principalColumns: new[] { "id", "business_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_cash_register_sessions_closed_by_user_id",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "closed_at",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "closed_by_user_id",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "closing_difference",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "closing_summary_snapshot",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "declared_closing_amount",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "expected_closing_amount",
                table: "cash_register_sessions");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "cash_register_sessions");
        }
    }
}
