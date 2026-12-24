using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderTakeawayAndPackaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "charges_snapshot",
                table: "sales",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "total_charges",
                table: "sales",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "is_takeaway",
                table: "sale_items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "category_id",
                table: "order_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "category_name",
                table: "order_items",
                type: "varchar",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_takeaway",
                table: "order_items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE order_items i
                SET category_id = c.id, category_name = c.name
                FROM products p
                JOIN categories c ON c.id = p.category_id AND c.business_id = p.business_id
                WHERE i.product_id = p.id AND i.business_id = p.business_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "charges_snapshot",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "total_charges",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "is_takeaway",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "category_id",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "category_name",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "is_takeaway",
                table: "order_items");
        }
    }
}
