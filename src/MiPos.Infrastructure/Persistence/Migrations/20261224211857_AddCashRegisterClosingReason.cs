using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterClosingReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "closing_reason_id",
                table: "cash_register_sessions",
                type: "integer",
                nullable: true);

            migrationBuilder.InsertData(
                table: "typologies",
                columns: new[] { "id", "code", "description", "group_id", "is_active", "name", "parent_id", "sort_order" },
                values: new object[,]
                {
                    { 39, "END_OF_SHIFT", null, 13, true, "Fin de turno", null, 1 },
                    { 40, "OPERATOR_CHANGE", null, 13, true, "Cambio de responsable", null, 2 },
                    { 41, "BUSINESS_CLOSING", null, 13, true, "Cierre del establecimiento", null, 3 },
                    { 42, "OPERATIONAL_INCIDENT", null, 13, true, "Incidencia operativa", null, 4 },
                    { 43, "OTHER", null, 13, true, "Otro", null, 5 }
                });

            migrationBuilder.AddForeignKey(
                name: "fk_cash_register_sessions_closing_reason_id",
                table: "cash_register_sessions",
                column: "closing_reason_id",
                principalTable: "typologies",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_cash_register_sessions_closing_reason_id",
                table: "cash_register_sessions");

            migrationBuilder.DeleteData(
                table: "typologies",
                keyColumn: "id",
                keyValue: 39);

            migrationBuilder.DeleteData(
                table: "typologies",
                keyColumn: "id",
                keyValue: 40);

            migrationBuilder.DeleteData(
                table: "typologies",
                keyColumn: "id",
                keyValue: 41);

            migrationBuilder.DeleteData(
                table: "typologies",
                keyColumn: "id",
                keyValue: 42);

            migrationBuilder.DeleteData(
                table: "typologies",
                keyColumn: "id",
                keyValue: 43);

            migrationBuilder.DropColumn(
                name: "closing_reason_id",
                table: "cash_register_sessions");
        }
    }
}
