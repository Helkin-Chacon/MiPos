using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnableBankTransferPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "payment_methods",
                columns: new[] { "id", "affects_cash_register", "code", "is_active", "name", "requires_reference" },
                values: new object[] { new Guid("c4b17efa-4372-4e8a-b04a-33060834f3e1"), false, "BANK_TRANSFER", true, "Transferencia bancaria", false });

            migrationBuilder.Sql("""
                INSERT INTO business_payment_methods
                    (id, business_id, payment_method_id, is_active, created_at, updated_at, version)
                SELECT gen_random_uuid(), b.id, m.id, true, now(), now(), 1
                FROM businesses b
                CROSS JOIN payment_methods m
                WHERE b.deleted_at IS NULL AND m.code = 'BANK_TRANSFER';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM business_payment_methods
                WHERE payment_method_id = 'c4b17efa-4372-4e8a-b04a-33060834f3e1';
                """);

            migrationBuilder.DeleteData(
                table: "payment_methods",
                keyColumn: "id",
                keyValue: new Guid("c4b17efa-4372-4e8a-b04a-33060834f3e1"));
        }
    }
}
