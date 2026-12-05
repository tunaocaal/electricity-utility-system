using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriberIsSynthetic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_synthetic",
                schema: "subscriptions",
                table: "subscribers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        
            // Elle eklendi: bu kural gelmeden girilmiş kayıtların hepsi geliştirme/demo verisi.
            migrationBuilder.Sql("UPDATE subscriptions.subscribers SET is_synthetic = true;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_synthetic",
                schema: "subscriptions",
                table: "subscribers");
        }
    }
}
