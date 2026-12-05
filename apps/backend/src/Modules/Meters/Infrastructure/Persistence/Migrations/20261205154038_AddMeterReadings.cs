using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Meters.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMeterReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "meter_readings",
                schema: "meters",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    meter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consumption_point_id = table.Column<Guid>(type: "uuid", nullable: false),
                    value = table.Column<decimal>(type: "numeric(11,3)", precision: 11, scale: 3, nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    read_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meter_readings", x => x.id);
                    table.CheckConstraint("ck_meter_readings_value_not_negative", "value >= 0");
                    table.ForeignKey(
                        name: "FK_meter_readings_meters_meter_id",
                        column: x => x.meter_id,
                        principalSchema: "meters",
                        principalTable: "meters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_meter_readings_consumption_point_id_read_at",
                schema: "meters",
                table: "meter_readings",
                columns: new[] { "consumption_point_id", "read_at" });

            migrationBuilder.CreateIndex(
                name: "IX_meter_readings_meter_id_read_at",
                schema: "meters",
                table: "meter_readings",
                columns: new[] { "meter_id", "read_at" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "meter_readings",
                schema: "meters");
        }
    }
}
