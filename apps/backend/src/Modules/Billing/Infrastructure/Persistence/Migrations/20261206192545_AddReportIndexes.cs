using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Billing.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReportIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_invoices_issue_date",
                schema: "billing",
                table: "invoices",
                column: "issue_date");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_unpaid_due_date",
                schema: "billing",
                table: "invoices",
                columns: new[] { "due_date", "subscription_id" },
                filter: "status = 'Approved' AND payment_status <> 'Paid'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_issue_date",
                schema: "billing",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_unpaid_due_date",
                schema: "billing",
                table: "invoices");
        }
    }
}
