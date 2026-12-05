using Kcetas.Locations.Domain;

namespace Kcetas.Locations.Infrastructure.Persistence.Seed;

// KCETAŞ'ın hizmet bölgesi Kayseri: şimdilik yalnızca Kayseri'nin 16 ilçesi.
// Id = plaka kodu * 100 + sıra (3801, 3802...): sabit, okunur ve iller arasında çakışmaz.
// Başka bir ilin ilçeleri gerekirse aynı düzenle buraya eklenir (Sivas için 5801...).
public static class DistrictSeed
{
    private const int Kayseri = 38;

    public static readonly District[] All =
    [
        District.Create(3801, Kayseri, "Akkışla"),
        District.Create(3802, Kayseri, "Bünyan"),
        District.Create(3803, Kayseri, "Develi"),
        District.Create(3804, Kayseri, "Felahiye"),
        District.Create(3805, Kayseri, "Hacılar"),
        District.Create(3806, Kayseri, "İncesu"),
        District.Create(3807, Kayseri, "Kocasinan"),
        District.Create(3808, Kayseri, "Melikgazi"),
        District.Create(3809, Kayseri, "Özvatan"),
        District.Create(3810, Kayseri, "Pınarbaşı"),
        District.Create(3811, Kayseri, "Sarıoğlan"),
        District.Create(3812, Kayseri, "Sarız"),
        District.Create(3813, Kayseri, "Talas"),
        District.Create(3814, Kayseri, "Tomarza"),
        District.Create(3815, Kayseri, "Yahyalı"),
        District.Create(3816, Kayseri, "Yeşilhisar"),
    ];
}
