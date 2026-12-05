using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Meters.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReadingBilledInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "billed_invoice_id",
                schema: "meters",
                table: "meter_readings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_meter_readings_billed_invoice_id",
                schema: "meters",
                table: "meter_readings",
                column: "billed_invoice_id",
                filter: "billed_invoice_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_meter_readings_billed_invoice_id",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "billed_invoice_id",
                schema: "meters",
                table: "meter_readings");
        }
    }
}
