using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscribers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "subscribers",
                schema: "subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    national_id = table.Column<string>(type: "character(11)", fixedLength: true, maxLength: 11, nullable: true),
                    company_name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    tax_number = table.Column<string>(type: "character(10)", fixedLength: true, maxLength: 10, nullable: true),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscribers", x => x.id);
                    table.CheckConstraint("ck_subscribers_type_fields", "(type = 'Individual' AND national_id IS NOT NULL AND first_name IS NOT NULL AND last_name IS NOT NULL AND tax_number IS NULL AND company_name IS NULL) OR (type = 'Corporate' AND tax_number IS NOT NULL AND company_name IS NOT NULL AND national_id IS NULL AND first_name IS NULL AND last_name IS NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_subscribers_national_id",
                schema: "subscriptions",
                table: "subscribers",
                column: "national_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_subscribers_tax_number",
                schema: "subscriptions",
                table: "subscribers",
                column: "tax_number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "subscribers",
                schema: "subscriptions");
        }
    }
}
