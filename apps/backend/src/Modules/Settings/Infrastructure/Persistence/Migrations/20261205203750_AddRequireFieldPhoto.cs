using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Settings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRequireFieldPhoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "settings",
                table: "parameters",
                columns: new[] { "key", "updated_at", "updated_by_user_id", "value" },
                values: new object[] { "workorders.require_photo", null, null, 0m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "settings",
                table: "parameters",
                keyColumn: "key",
                keyValue: "workorders.require_photo");
        }
    }
}
