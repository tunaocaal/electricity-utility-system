using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kcetas.Billing.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "billing");

            migrationBuilder.CreateSequence(
                name: "invoice_number_seq",
                schema: "billing");

            migrationBuilder.CreateTable(
                name: "tariff_rates",
                schema: "billing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    consumer_group = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                    energy_unit_price = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    distribution_unit_price = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    consumption_tax_rate = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    vat_rate = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tariff_rates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "invoices",
                schema: "billing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'KC' || to_char(current_date, 'YYYY') || lpad(nextval('billing.invoice_number_seq')::text, 7, '0')"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_number = table.Column<long>(type: "bigint", nullable: false),
                    subscriber_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscriber_name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    consumption_point_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unique_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    period_start_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    period_end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consumption_kwh = table.Column<decimal>(type: "numeric(16,3)", precision: 16, scale: 3, nullable: false),
                    tariff_rate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    tax_total = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    total = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancellation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoices", x => x.id);
                    table.CheckConstraint("ck_invoices_period", "period_end_at > period_start_at");
                    table.CheckConstraint("ck_invoices_total", "total = subtotal + tax_total");
                    table.ForeignKey(
                        name: "FK_invoices_tariff_rates_tariff_rate_id",
                        column: x => x.tariff_rate_id,
                        principalSchema: "billing",
                        principalTable: "tariff_rates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_lines",
                schema: "billing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_order = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(16,3)", precision: 16, scale: 3, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_lines", x => x.id);
                    table.ForeignKey(
                        name: "FK_invoice_lines_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalSchema: "billing",
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "invoice_readings",
                schema: "billing",
                columns: table => new
                {
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reading_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_readings", x => new { x.invoice_id, x.reading_id });
                    table.ForeignKey(
                        name: "FK_invoice_readings_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalSchema: "billing",
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "billing",
                table: "tariff_rates",
                columns: new[] { "id", "consumer_group", "consumption_tax_rate", "created_at", "created_by_user_id", "distribution_unit_price", "energy_unit_price", "valid_from", "vat_rate" },
                values: new object[,]
                {
                    { new Guid("0193a000-0000-7000-8000-000000000001"), "Residential", 0.01m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("00000000-0000-0000-0000-000000000000"), 0.9500m, 1.8000m, new DateOnly(2026, 1, 1), 0.20m },
                    { new Guid("0193a000-0000-7000-8000-000000000002"), "Commercial", 0.05m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("00000000-0000-0000-0000-000000000000"), 1.1000m, 2.6000m, new DateOnly(2026, 1, 1), 0.20m },
                    { new Guid("0193a000-0000-7000-8000-000000000003"), "Industrial", 0.05m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("00000000-0000-0000-0000-000000000000"), 0.8000m, 2.3000m, new DateOnly(2026, 1, 1), 0.20m },
                    { new Guid("0193a000-0000-7000-8000-000000000004"), "Agricultural", 0.05m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("00000000-0000-0000-0000-000000000000"), 0.9000m, 2.1000m, new DateOnly(2026, 1, 1), 0.20m },
                    { new Guid("0193a000-0000-7000-8000-000000000005"), "Lighting", 0.05m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("00000000-0000-0000-0000-000000000000"), 0.9500m, 2.4000m, new DateOnly(2026, 1, 1), 0.20m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_invoice_id",
                schema: "billing",
                table: "invoice_lines",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_readings_reading_id",
                schema: "billing",
                table: "invoice_readings",
                column: "reading_id");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_number",
                schema: "billing",
                table: "invoices",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoices_subscription_id_period_end_at",
                schema: "billing",
                table: "invoices",
                columns: new[] { "subscription_id", "period_end_at" });

            migrationBuilder.CreateIndex(
                name: "IX_invoices_tariff_rate_id",
                schema: "billing",
                table: "invoices",
                column: "tariff_rate_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_one_calculated_per_subscription",
                schema: "billing",
                table: "invoices",
                column: "subscription_id",
                unique: true,
                filter: "status = 'Calculated'");

            migrationBuilder.CreateIndex(
                name: "IX_tariff_rates_consumer_group_valid_from",
                schema: "billing",
                table: "tariff_rates",
                columns: new[] { "consumer_group", "valid_from" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "invoice_lines",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "invoice_readings",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "invoices",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "tariff_rates",
                schema: "billing");

            migrationBuilder.DropSequence(
                name: "invoice_number_seq",
                schema: "billing");
        }
    }
}
