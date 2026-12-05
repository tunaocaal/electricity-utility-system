using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriberNumberContactAndConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "subscriber_number_seq",
                schema: "subscriptions",
                startValue: 5000001L);

            migrationBuilder.AddColumn<bool>(
                name: "email_consent",
                schema: "subscriptions",
                table: "subscribers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "mailing_address",
                schema: "subscriptions",
                table: "subscribers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "number",
                schema: "subscriptions",
                table: "subscribers",
                type: "bigint",
                nullable: false,
                defaultValueSql: "nextval('subscriptions.subscriber_number_seq')");

            migrationBuilder.AddColumn<bool>(
                name: "sms_consent",
                schema: "subscriptions",
                table: "subscribers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_subscribers_number",
                schema: "subscriptions",
                table: "subscribers",
                column: "number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_subscribers_number",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropColumn(
                name: "email_consent",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropColumn(
                name: "mailing_address",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropColumn(
                name: "number",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropColumn(
                name: "sms_consent",
                schema: "subscriptions",
                table: "subscribers");

            migrationBuilder.DropSequence(
                name: "subscriber_number_seq",
                schema: "subscriptions");
        }
    }
}
