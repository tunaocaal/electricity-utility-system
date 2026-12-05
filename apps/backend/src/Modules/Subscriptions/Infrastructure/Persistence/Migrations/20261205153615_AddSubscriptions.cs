using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "subscription_number_seq",
                schema: "subscriptions",
                startValue: 100001L);

            migrationBuilder.CreateTable(
                name: "subscriptions",
                schema: "subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('subscriptions.subscription_number_seq')"),
                    subscriber_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consumption_point_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    security_deposit = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    terminated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscriptions", x => x.id);
                    table.CheckConstraint("ck_subscriptions_deposit_not_negative", "security_deposit >= 0");
                    table.CheckConstraint("ck_subscriptions_end_after_start", "end_date IS NULL OR end_date >= start_date");
                    table.ForeignKey(
                        name: "FK_subscriptions_consumption_points_consumption_point_id",
                        column: x => x.consumption_point_id,
                        principalSchema: "subscriptions",
                        principalTable: "consumption_points",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_subscriptions_subscribers_subscriber_id",
                        column: x => x.subscriber_id,
                        principalSchema: "subscriptions",
                        principalTable: "subscribers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_number",
                schema: "subscriptions",
                table: "subscriptions",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subscriptions_subscriber_id",
                schema: "subscriptions",
                table: "subscriptions",
                column: "subscriber_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_one_active_per_point",
                schema: "subscriptions",
                table: "subscriptions",
                column: "consumption_point_id",
                unique: true,
                filter: "status = 'Active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "subscriptions",
                schema: "subscriptions");

            migrationBuilder.DropSequence(
                name: "subscription_number_seq",
                schema: "subscriptions");
        }
    }
}
