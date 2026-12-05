using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_subscriptions_one_active_per_point",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "activated_at",
                schema: "subscriptions",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deposit_paid_at",
                schema: "subscriptions",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "start_meter_id",
                schema: "subscriptions",
                table: "subscriptions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "start_reading_id",
                schema: "subscriptions",
                table: "subscriptions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "start_reading_value",
                schema: "subscriptions",
                table: "subscriptions",
                type: "numeric(11,3)",
                precision: 11,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "connection_approved_at",
                schema: "subscriptions",
                table: "consumption_points",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_one_open_per_point",
                schema: "subscriptions",
                table: "subscriptions",
                column: "consumption_point_id",
                unique: true,
                filter: "status <> 'Terminated'");
        
            // Elle eklendi: mevcut veriyi yeni kurallara uydur.
            // - Bağlantısı onaylı sayılan noktalar: onay zamanı = oluşturma zamanı.
            // - Zaten aktif sözleşmeler: güvence ödenmiş ve aktifleşmiş sayılır (başlangıç endeksi bilinmiyor, boş).
            migrationBuilder.Sql("""
                UPDATE subscriptions.consumption_points SET connection_approved_at = created_at
                WHERE status <> 'PendingConnection' AND connection_approved_at IS NULL;

                UPDATE subscriptions.subscriptions SET activated_at = created_at,
                    deposit_paid_at = CASE WHEN security_deposit > 0 THEN created_at END
                WHERE status = 'Active';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_subscriptions_one_open_per_point",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "activated_at",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "deposit_paid_at",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "start_meter_id",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "start_reading_id",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "start_reading_value",
                schema: "subscriptions",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "connection_approved_at",
                schema: "subscriptions",
                table: "consumption_points");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_one_active_per_point",
                schema: "subscriptions",
                table: "subscriptions",
                column: "consumption_point_id",
                unique: true,
                filter: "status = 'Active'");
        }
    }
}
