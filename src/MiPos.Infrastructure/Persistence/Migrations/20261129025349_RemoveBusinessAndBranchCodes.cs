using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveBusinessAndBranchCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_businesses_code",
                table: "businesses");

            migrationBuilder.DropIndex(
                name: "ux_branches_business_id_code",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "code",
                table: "businesses");

            migrationBuilder.DropColumn(
                name: "code",
                table: "branches");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "businesses",
                type: "varchar",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "branches",
                type: "varchar",
                nullable: true);

            // The removed code values cannot be recovered. Use the existing UUIDs as unique rollback values.
            migrationBuilder.Sql("""
                UPDATE businesses SET code = id::text;
                UPDATE branches SET code = id::text;
                ALTER TABLE businesses ALTER COLUMN code SET NOT NULL;
                ALTER TABLE branches ALTER COLUMN code SET NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "ux_businesses_code",
                table: "businesses",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_branches_business_id_code",
                table: "branches",
                columns: new[] { "business_id", "code" },
                unique: true);
        }
    }
}
