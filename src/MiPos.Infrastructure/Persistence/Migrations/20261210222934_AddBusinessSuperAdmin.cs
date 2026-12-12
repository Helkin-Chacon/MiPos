using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessSuperAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO roles (id, business_id, code, name, created_at, updated_at)
                SELECT gen_random_uuid(), id, 'SUPERADMIN', 'Superadministrador', created_at, created_at
                FROM businesses
                ON CONFLICT (business_id, code) DO NOTHING;

                INSERT INTO role_permissions (business_id, role_id, permission_id)
                SELECT roles.business_id, roles.id, permissions.id
                FROM roles CROSS JOIN permissions
                WHERE roles.code IN ('ADMINISTRATOR', 'SUPERADMIN')
                ON CONFLICT (business_id, role_id, permission_id) DO NOTHING;

                WITH initial_administrators AS (
                    SELECT DISTINCT ON (users.business_id) users.id, users.business_id
                    FROM users
                    JOIN roles ON roles.id = users.role_id AND roles.business_id = users.business_id
                    WHERE roles.code = 'ADMINISTRATOR' AND users.is_active AND users.deleted_at IS NULL
                    ORDER BY users.business_id, users.created_at, users.id
                )
                UPDATE users
                SET role_id = superadmin.id, updated_at = now(), version = users.version + 1
                FROM initial_administrators
                JOIN roles AS superadmin ON superadmin.business_id = initial_administrators.business_id
                    AND superadmin.code = 'SUPERADMIN'
                WHERE users.id = initial_administrators.id;

                CREATE OR REPLACE FUNCTION grant_permission_to_administrators() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    INSERT INTO role_permissions (business_id, role_id, permission_id)
                    SELECT business_id, id, NEW.id
                    FROM roles
                    WHERE code IN ('ADMINISTRATOR', 'SUPERADMIN')
                    ON CONFLICT (business_id, role_id, permission_id) DO NOTHING;
                    RETURN NEW;
                END;
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE users
                SET role_id = administrator.id, updated_at = now(), version = users.version + 1
                FROM roles AS superadmin
                JOIN roles AS administrator ON administrator.business_id = superadmin.business_id
                    AND administrator.code = 'ADMINISTRATOR'
                WHERE users.role_id = superadmin.id AND users.business_id = superadmin.business_id
                    AND superadmin.code = 'SUPERADMIN';

                DELETE FROM role_permissions
                USING roles
                WHERE roles.code = 'SUPERADMIN' AND role_permissions.role_id = roles.id
                    AND role_permissions.business_id = roles.business_id;

                DELETE FROM roles WHERE code = 'SUPERADMIN';

                CREATE OR REPLACE FUNCTION grant_permission_to_administrators() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    INSERT INTO role_permissions (business_id, role_id, permission_id)
                    SELECT business_id, id, NEW.id
                    FROM roles
                    WHERE code = 'ADMINISTRATOR'
                    ON CONFLICT (business_id, role_id, permission_id) DO NOTHING;
                    RETURN NEW;
                END;
                $$;
                """);
        }
    }
}
