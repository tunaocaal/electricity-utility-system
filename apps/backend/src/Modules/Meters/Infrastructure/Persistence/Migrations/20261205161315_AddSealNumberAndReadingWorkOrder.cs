using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Meters.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSealNumberAndReadingWorkOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "seal_number",
                schema: "meters",
                table: "meters",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "work_order_id",
                schema: "meters",
                table: "meter_readings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_meter_readings_work_order_id",
                schema: "meters",
                table: "meter_readings",
                column: "work_order_id",
                filter: "work_order_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_meter_readings_work_order_id",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "seal_number",
                schema: "meters",
                table: "meters");

            migrationBuilder.DropColumn(
                name: "work_order_id",
                schema: "meters",
                table: "meter_readings");
        }
    }
}
