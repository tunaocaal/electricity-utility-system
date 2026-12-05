using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriberProtection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "protection",
                schema: "subscriptions",
                table: "subscribers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "protection_changed_at",
                schema: "subscriptions",
                table: "subscribers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "protection_reason",
                schema: "subscriptions",
                table: "subscribers",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "protection",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropColumn(
                name: "protection_changed_at",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropColumn(
                name: "protection_reason",
                schema: "subscriptions",
                table: "subscribers");
        }
    }
}
