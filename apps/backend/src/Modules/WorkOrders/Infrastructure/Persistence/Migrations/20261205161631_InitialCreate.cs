using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.WorkOrders.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "work_orders");

            migrationBuilder.CreateSequence(
                name: "work_order_number_seq",
                schema: "work_orders",
                startValue: 700001L);

            migrationBuilder.CreateTable(
                name: "work_orders",
                schema: "work_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('work_orders.work_order_number_seq')"),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    consumption_point_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    planned_date = table.Column<DateOnly>(type: "date", nullable: true),
                    assigned_to_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    new_meter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    seal_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    initial_reading = table.Column<decimal>(type: "numeric(11,3)", precision: 11, scale: 3, nullable: true),
                    final_reading = table.Column<decimal>(type: "numeric(11,3)", precision: 11, scale: 3, nullable: true),
                    report_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    result_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_orders", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_work_orders_assigned_to_user_id_status",
                schema: "work_orders",
                table: "work_orders",
                columns: new[] { "assigned_to_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_work_orders_number",
                schema: "work_orders",
                table: "work_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_one_open_per_point_and_type",
                schema: "work_orders",
                table: "work_orders",
                columns: new[] { "consumption_point_id", "type" },
                unique: true,
                filter: "status IN ('Open', 'Assigned', 'InProgress')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "work_orders",
                schema: "work_orders");

            migrationBuilder.DropSequence(
                name: "work_order_number_seq",
                schema: "work_orders");
        }
    }
}
