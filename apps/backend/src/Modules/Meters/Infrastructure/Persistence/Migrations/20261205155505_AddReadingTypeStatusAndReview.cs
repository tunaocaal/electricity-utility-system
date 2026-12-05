using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Meters.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReadingTypeStatusAndReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "value",
                schema: "meters",
                table: "meter_readings",
                type: "numeric(11,3)",
                precision: 11,
                scale: 3,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(11,3)",
                oldPrecision: 11,
                oldScale: 3);

            migrationBuilder.AddColumn<string>(
                name: "anomaly_reason",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "consumption",
                schema: "meters",
                table: "meter_readings",
                type: "numeric(16,3)",
                precision: 16,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_anomaly",
                schema: "meters",
                table: "meter_readings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "note",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "previous_value",
                schema: "meters",
                table: "meter_readings",
                type: "numeric(11,3)",
                precision: 11,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "rejection_reason",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reviewed_at",
                schema: "meters",
                table: "meter_readings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewed_by_user_id",
                schema: "meters",
                table: "meter_readings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "status",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Approved");

            migrationBuilder.AddColumn<string>(
                name: "type",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Periodic");

            migrationBuilder.AddColumn<string>(
                name: "unreadable_reason",
                schema: "meters",
                table: "meter_readings",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            // Added by hand: fill the previous index and consumption for existing readings (they are now stored
            // when the reading is taken). The defaults were also set by hand: old readings are Manual / Periodic /
            // Approved.
            migrationBuilder.Sql("""
                UPDATE meters.meter_readings r
                SET previous_value = x.prev,
                    consumption = (r.value - x.prev) * m.multiplier
                FROM (SELECT id, lag(value) OVER (PARTITION BY meter_id ORDER BY read_at) AS prev
                      FROM meters.meter_readings) x
                JOIN meters.meters m ON true
                WHERE x.id = r.id AND m.id = r.meter_id AND x.prev IS NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_meter_readings_one_pending_per_meter",
                schema: "meters",
                table: "meter_readings",
                column: "meter_id",
                unique: true,
                filter: "status = 'PendingReview'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_meter_readings_value_or_reason",
                schema: "meters",
                table: "meter_readings",
                sql: "(value IS NULL) = (unreadable_reason IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_meter_readings_one_pending_per_meter",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_meter_readings_value_or_reason",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "anomaly_reason",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "consumption",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "is_anomaly",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "note",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "previous_value",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "rejection_reason",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "reviewed_by_user_id",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "source",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "status",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "type",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "unreadable_reason",
                schema: "meters",
                table: "meter_readings");

            migrationBuilder.AlterColumn<decimal>(
                name: "value",
                schema: "meters",
                table: "meter_readings",
                type: "numeric(11,3)",
                precision: 11,
                scale: 3,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(11,3)",
                oldPrecision: 11,
                oldScale: 3,
                oldNullable: true);
        }
    }
}
