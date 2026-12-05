using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Meters.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMeterInstallation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "consumption_point_id",
                schema: "meters",
                table: "meters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "installed_at",
                schema: "meters",
                table: "meters",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_meters_consumption_point_id",
                schema: "meters",
                table: "meters",
                column: "consumption_point_id",
                unique: true,
                filter: "consumption_point_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_meters_consumption_point_id",
                schema: "meters",
                table: "meters");

            migrationBuilder.DropColumn(
                name: "consumption_point_id",
                schema: "meters",
                table: "meters");

            migrationBuilder.DropColumn(
                name: "installed_at",
                schema: "meters",
                table: "meters");
        }
    }
}
