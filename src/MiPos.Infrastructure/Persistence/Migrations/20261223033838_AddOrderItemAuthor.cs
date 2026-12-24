using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderItemAuthor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "added_at",
                table: "order_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "added_by_name",
                table: "order_items",
                type: "varchar",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "added_by_role_name",
                table: "order_items",
                type: "varchar",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "added_at",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "added_by_name",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "added_by_role_name",
                table: "order_items");
        }
    }
}
