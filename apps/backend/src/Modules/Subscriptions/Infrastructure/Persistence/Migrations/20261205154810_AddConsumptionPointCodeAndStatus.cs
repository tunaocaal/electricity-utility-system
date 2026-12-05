using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConsumptionPointCodeAndStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "consumption_point_code_seq",
                schema: "subscriptions",
                startValue: 1000000001L);

            migrationBuilder.AddColumn<decimal>(
                name: "latitude",
                schema: "subscriptions",
                table: "consumption_points",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "longitude",
                schema: "subscriptions",
                table: "consumption_points",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                schema: "subscriptions",
                table: "consumption_points",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                // Edited by hand: existing points are "connectable" first; those with an active
                // contract are made "Active" by the SQL below.
                defaultValue: "Connectable");

            migrationBuilder.AddColumn<string>(
                name: "unique_code",
                schema: "subscriptions",
                table: "consumption_points",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValueSql: "nextval('subscriptions.consumption_point_code_seq')::text");

            migrationBuilder.CreateIndex(
                name: "IX_consumption_points_unique_code",
                schema: "subscriptions",
                table: "consumption_points",
                column: "unique_code",
                unique: true);

            // Existing data: points with an active contract are Active.
            migrationBuilder.Sql("""
                UPDATE subscriptions.consumption_points p
                SET status = 'Active'
                WHERE EXISTS (SELECT 1 FROM subscriptions.subscriptions s
                              WHERE s.consumption_point_id = p.id AND s.status = 'Active');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_consumption_points_unique_code",
                schema: "subscriptions",
                table: "consumption_points");

            migrationBuilder.DropColumn(
                name: "latitude",
                schema: "subscriptions",
                table: "consumption_points");

            migrationBuilder.DropColumn(
                name: "longitude",
                schema: "subscriptions",
                table: "consumption_points");

            migrationBuilder.DropColumn(
                name: "status",
                schema: "subscriptions",
                table: "consumption_points");

            migrationBuilder.DropColumn(
                name: "unique_code",
                schema: "subscriptions",
                table: "consumption_points");

            migrationBuilder.DropSequence(
                name: "consumption_point_code_seq",
                schema: "subscriptions");
        }
    }
}
