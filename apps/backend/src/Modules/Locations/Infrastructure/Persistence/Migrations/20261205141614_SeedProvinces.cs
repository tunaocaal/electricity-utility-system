using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kcetas.Locations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedProvinces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "locations",
                table: "provinces",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Adana" },
                    { 2, "Adıyaman" },
                    { 3, "Afyonkarahisar" },
                    { 4, "Ağrı" },
                    { 5, "Amasya" },
                    { 6, "Ankara" },
                    { 7, "Antalya" },
                    { 8, "Artvin" },
                    { 9, "Aydın" },
                    { 10, "Balıkesir" },
                    { 11, "Bilecik" },
                    { 12, "Bingöl" },
                    { 13, "Bitlis" },
                    { 14, "Bolu" },
                    { 15, "Burdur" },
                    { 16, "Bursa" },
                    { 17, "Çanakkale" },
                    { 18, "Çankırı" },
                    { 19, "Çorum" },
                    { 20, "Denizli" },
                    { 21, "Diyarbakır" },
                    { 22, "Edirne" },
                    { 23, "Elazığ" },
                    { 24, "Erzincan" },
                    { 25, "Erzurum" },
                    { 26, "Eskişehir" },
                    { 27, "Gaziantep" },
                    { 28, "Giresun" },
                    { 29, "Gümüşhane" },
                    { 30, "Hakkari" },
                    { 31, "Hatay" },
                    { 32, "Isparta" },
                    { 33, "Mersin" },
                    { 34, "İstanbul" },
                    { 35, "İzmir" },
                    { 36, "Kars" },
                    { 37, "Kastamonu" },
                    { 38, "Kayseri" },
                    { 39, "Kırklareli" },
                    { 40, "Kırşehir" },
                    { 41, "Kocaeli" },
                    { 42, "Konya" },
                    { 43, "Kütahya" },
                    { 44, "Malatya" },
                    { 45, "Manisa" },
                    { 46, "Kahramanmaraş" },
                    { 47, "Mardin" },
                    { 48, "Muğla" },
                    { 49, "Muş" },
                    { 50, "Nevşehir" },
                    { 51, "Niğde" },
                    { 52, "Ordu" },
                    { 53, "Rize" },
                    { 54, "Sakarya" },
                    { 55, "Samsun" },
                    { 56, "Siirt" },
                    { 57, "Sinop" },
                    { 58, "Sivas" },
                    { 59, "Tekirdağ" },
                    { 60, "Tokat" },
                    { 61, "Trabzon" },
                    { 62, "Tunceli" },
                    { 63, "Şanlıurfa" },
                    { 64, "Uşak" },
                    { 65, "Van" },
                    { 66, "Yozgat" },
                    { 67, "Zonguldak" },
                    { 68, "Aksaray" },
                    { 69, "Bayburt" },
                    { 70, "Karaman" },
                    { 71, "Kırıkkale" },
                    { 72, "Batman" },
                    { 73, "Şırnak" },
                    { 74, "Bartın" },
                    { 75, "Ardahan" },
                    { 76, "Iğdır" },
                    { 77, "Yalova" },
                    { 78, "Karabük" },
                    { 79, "Kilis" },
                    { 80, "Osmaniye" },
                    { 81, "Düzce" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 30);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 31);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 32);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 33);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 34);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 35);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 36);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 37);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 38);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 39);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 40);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 41);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 42);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 43);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 44);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 45);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 46);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 47);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 48);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 49);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 50);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 51);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 52);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 53);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 54);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 55);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 56);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 57);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 58);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 59);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 60);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 61);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 62);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 63);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 64);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 65);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 66);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 67);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 68);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 69);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 70);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 71);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 72);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 73);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 74);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 75);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 76);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 77);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 78);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 79);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 80);

            migrationBuilder.DeleteData(
                schema: "locations",
                table: "provinces",
                keyColumn: "id",
                keyValue: 81);
        }
    }
}
