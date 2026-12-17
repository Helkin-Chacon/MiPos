using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSuperAdminNeededPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION grant_permission_to_administrators() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    INSERT INTO role_permissions (business_id, role_id, permission_id)
                    SELECT business_id, id, NEW.id
                    FROM roles
                    WHERE code = 'SUPERADMIN' OR (code = 'ADMINISTRATOR' AND NEW.code <> 'SUPERADMIN_NEEDED')
                    ON CONFLICT (business_id, role_id, permission_id) DO NOTHING;
                    RETURN NEW;
                END;
                $$;
                """);

            migrationBuilder.UpdateData(
                table: "permissions",
                keyColumn: "id",
                keyValue: new Guid("ce203714-a5e9-47cb-bfb6-8b545844d874"),
                column: "description",
                value: "Configuración de la operación del POS, métodos de pago e impresión.");

            migrationBuilder.InsertData(
                table: "permissions",
                columns: new[] { "id", "code", "description", "name" },
                values: new object[] { new Guid("9c79df33-5a6e-4b22-b141-86e1d01b3ec4"), "SUPERADMIN_NEEDED", "Editar el negocio y crear o editar sus sedes. Exclusivo del superadministrador.", "Administrar negocio y sedes" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM role_permissions
                WHERE permission_id = '9c79df33-5a6e-4b22-b141-86e1d01b3ec4';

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

            migrationBuilder.UpdateData(
                table: "permissions",
                keyColumn: "id",
                keyValue: new Guid("ce203714-a5e9-47cb-bfb6-8b545844d874"),
                column: "description",
                value: "Configuración del negocio, operación del POS, métodos de pago e impresión.");

            migrationBuilder.DeleteData(
                table: "permissions",
                keyColumn: "id",
                keyValue: new Guid("9c79df33-5a6e-4b22-b141-86e1d01b3ec4"));
        }
    }
}
