using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AssignUsersToBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                WITH single_active_branch AS (
                    SELECT business_id, (array_agg(id))[1] AS id
                    FROM branches
                    WHERE is_active AND deleted_at IS NULL
                    GROUP BY business_id
                    HAVING count(*) = 1
                )
                UPDATE users AS account
                SET branch_id = branch.id
                FROM roles AS role, single_active_branch AS branch
                WHERE role.id = account.role_id AND role.business_id = account.business_id
                    AND role.code <> 'SUPERADMIN' AND branch.business_id = account.business_id;

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM users AS account
                        JOIN roles AS role ON role.id = account.role_id AND role.business_id = account.business_id
                        WHERE role.code <> 'SUPERADMIN' AND account.branch_id IS NULL
                    ) THEN
                        RAISE EXCEPTION 'Cannot assign existing users: their business must have exactly one active branch.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_branches_id_business_id",
                table: "branches",
                columns: new[] { "id", "business_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_users_branch_id",
                table: "users",
                columns: new[] { "branch_id", "business_id" },
                principalTable: "branches",
                principalColumns: new[] { "id", "business_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_branch_id",
                table: "users");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_branches_id_business_id",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "users");
        }
    }
}
