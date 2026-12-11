using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessContactAndBranchGeography : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "parent_id",
                table: "typologies",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "businesses",
                type: "varchar(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "logo_path",
                table: "businesses",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "department_id",
                table: "branches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "municipality_id",
                table: "branches",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_typologies_parent_id",
                table: "typologies",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "IX_branches_department_id",
                table: "branches",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_branches_municipality_id",
                table: "branches",
                column: "municipality_id");

            migrationBuilder.AddForeignKey(
                name: "fk_branches_department_id",
                table: "branches",
                column: "department_id",
                principalTable: "typologies",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_branches_municipality_id",
                table: "branches",
                column: "municipality_id",
                principalTable: "typologies",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_typologies_parent_id",
                table: "typologies",
                column: "parent_id",
                principalTable: "typologies",
                principalColumn: "id");

            using var catalog = typeof(AddBusinessContactAndBranchGeography).Assembly
                .GetManifestResourceStream("MiPos.Infrastructure.ColombiaDivipola.sql")
                ?? throw new InvalidOperationException("The DANE DIVIPOLA catalog is missing.");
            using var reader = new StreamReader(catalog);
            migrationBuilder.Sql(reader.ReadToEnd());
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_branches_department_id",
                table: "branches");

            migrationBuilder.DropForeignKey(
                name: "fk_branches_municipality_id",
                table: "branches");

            migrationBuilder.DropForeignKey(
                name: "fk_typologies_parent_id",
                table: "typologies");

            migrationBuilder.Sql("""
                DELETE FROM typologies
                WHERE group_id = 12 AND id BETWEEN 120000 AND 219999
                   OR group_id = 11 AND id BETWEEN 110000 AND 110099;
                """);

            migrationBuilder.DropIndex(
                name: "IX_typologies_parent_id",
                table: "typologies");

            migrationBuilder.DropIndex(
                name: "IX_branches_department_id",
                table: "branches");

            migrationBuilder.DropIndex(
                name: "IX_branches_municipality_id",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "parent_id",
                table: "typologies");

            migrationBuilder.DropColumn(
                name: "email",
                table: "businesses");

            migrationBuilder.DropColumn(
                name: "logo_path",
                table: "businesses");

            migrationBuilder.DropColumn(
                name: "department_id",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "municipality_id",
                table: "branches");
        }
    }
}
