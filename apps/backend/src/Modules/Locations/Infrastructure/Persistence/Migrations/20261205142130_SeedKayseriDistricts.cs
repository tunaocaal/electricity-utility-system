using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kcetas.Locations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedKayseriDistricts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "id",
                schema: "locations",
                table: "districts",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.InsertData(
                schema: "locations",
                table: "districts",
                columns: new[] { "id", "name", "province_id" },
                values: new object[,]
                {
                    { 3801, "Akkışla", 38 },
                    { 3802, "Bünyan", 38 },
                    { 3803, "Develi", 38 },
                    { 3804, "Felahiye", 38 },
                    { 3805, "Hacılar", 38 },
                    { 3806, "İncesu", 38 },
                    { 3807, "Kocasinan", 38 },
                    { 3808, "Melikgazi", 38 },
                    { 3809, "Özvatan", 38 },
                    { 3810, "Pınarbaşı", 38 },
                    { 3811, "Sarıoğlan", 38 },
                    { 3812, "Sarız", 38 },
                    { 3813, "Talas", 38 },
                    { 3814, "Tomarza", 38 },
                    { 3815, "Yahyalı", 38 },
                    { 3816, "Yeşilhisar", 38 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3801);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3802);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3803);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3804);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3805);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3806);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3807);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3808);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3809);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3810);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3811);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3812);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3813);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3814);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3815);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "districts",
                keyColumn: "id",
                keyValue: 3816);

            migrationBuilder.AlterColumn<int>(
                name: "id",
                schema: "locations",
                table: "districts",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
        }
    }
}
