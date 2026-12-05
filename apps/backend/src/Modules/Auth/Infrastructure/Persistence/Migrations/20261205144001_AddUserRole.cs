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
                // Elle değiştirildi ("" yerine): tablodaki mevcut kullanıcılar Staff olsun.
                // "" kalsaydı EF Core o satırları UserRole enum'una çeviremez, okurken hata verirdi.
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
