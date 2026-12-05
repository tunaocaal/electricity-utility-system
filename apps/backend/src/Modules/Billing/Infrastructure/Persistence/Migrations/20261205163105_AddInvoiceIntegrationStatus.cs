using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Billing.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceIntegrationStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "gib_reference",
                schema: "billing",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "integration_status",
                schema: "billing",
                table: "invoices",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "NotQueued");

            migrationBuilder.AddColumn<bool>(
                name: "subscriber_is_corporate",
                schema: "billing",
                table: "invoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "gib_reference",
                schema: "billing",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "integration_status",
                schema: "billing",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "subscriber_is_corporate",
                schema: "billing",
                table: "invoices");
        }
    }
}
