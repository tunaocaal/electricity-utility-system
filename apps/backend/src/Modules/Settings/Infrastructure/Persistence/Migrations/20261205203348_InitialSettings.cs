using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kcetas.Settings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "settings");

            migrationBuilder.CreateTable(
                name: "parameters",
                schema: "settings",
                columns: table => new
                {
                    key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parameters", x => x.key);
                });

            migrationBuilder.InsertData(
                schema: "settings",
                table: "parameters",
                columns: new[] { "key", "updated_at", "updated_by_user_id", "value" },
                values: new object[,]
                {
                    { "billing.disconnection_wait_business_days", null, null, 5m },
                    { "billing.due_days", null, null, 15m },
                    { "billing.reconnection_fee", null, null, 250m },
                    { "integration.outbox_max_attempts", null, null, 5m },
                    { "readings.high_consumption_factor", null, null, 3m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "parameters",
                schema: "settings");
        }
    }
}
