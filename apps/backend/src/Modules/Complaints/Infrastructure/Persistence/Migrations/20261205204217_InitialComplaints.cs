using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Complaints.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialComplaints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "complaints");

            migrationBuilder.CreateSequence(
                name: "complaint_number_seq",
                schema: "complaints",
                startValue: 900001L);

            migrationBuilder.CreateTable(
                name: "complaints",
                schema: "complaints",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('complaints.complaint_number_seq')"),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    channel = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    subscriber_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_id = table.Column<Guid>(type: "uuid", nullable: true),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reading_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    assigned_to_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolution = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_complaints", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_invoice_id",
                schema: "complaints",
                table: "complaints",
                column: "invoice_id",
                unique: true,
                filter: "invoice_id IS NOT NULL AND status IN ('Open', 'InReview')");

            migrationBuilder.CreateIndex(
                name: "IX_complaints_number",
                schema: "complaints",
                table: "complaints",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_complaints_reading_id",
                schema: "complaints",
                table: "complaints",
                column: "reading_id",
                unique: true,
                filter: "reading_id IS NOT NULL AND status IN ('Open', 'InReview')");

            migrationBuilder.CreateIndex(
                name: "IX_complaints_status_due_date",
                schema: "complaints",
                table: "complaints",
                columns: new[] { "status", "due_date" });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_subscriber_id",
                schema: "complaints",
                table: "complaints",
                column: "subscriber_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "complaints",
                schema: "complaints");

            migrationBuilder.DropSequence(
                name: "complaint_number_seq",
                schema: "complaints");
        }
    }
}
