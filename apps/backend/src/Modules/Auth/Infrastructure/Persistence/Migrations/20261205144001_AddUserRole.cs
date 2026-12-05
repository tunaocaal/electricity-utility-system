using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Auth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "role",
                schema: "auth",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                // Edited by hand (instead of ""): existing users in the table become Staff. With ""
                // EF Core could not map those rows to the UserRole enum and reading would fail.
                defaultValue: "Staff");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "role",
                schema: "auth",
                table: "users");
        }
    }
}
