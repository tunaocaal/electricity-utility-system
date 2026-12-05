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
        new() { Id = 3801, ProvinceId = Kayseri, Name = "Akkışla" },
        new() { Id = 3802, ProvinceId = Kayseri, Name = "Bünyan" },
        new() { Id = 3803, ProvinceId = Kayseri, Name = "Develi" },
        new() { Id = 3804, ProvinceId = Kayseri, Name = "Felahiye" },
        new() { Id = 3805, ProvinceId = Kayseri, Name = "Hacılar" },
        new() { Id = 3806, ProvinceId = Kayseri, Name = "İncesu" },
        new() { Id = 3807, ProvinceId = Kayseri, Name = "Kocasinan" },
        new() { Id = 3808, ProvinceId = Kayseri, Name = "Melikgazi" },
        new() { Id = 3809, ProvinceId = Kayseri, Name = "Özvatan" },
        new() { Id = 3810, ProvinceId = Kayseri, Name = "Pınarbaşı" },
        new() { Id = 3811, ProvinceId = Kayseri, Name = "Sarıoğlan" },
        new() { Id = 3812, ProvinceId = Kayseri, Name = "Sarız" },
        new() { Id = 3813, ProvinceId = Kayseri, Name = "Talas" },
        new() { Id = 3814, ProvinceId = Kayseri, Name = "Tomarza" },
        new() { Id = 3815, ProvinceId = Kayseri, Name = "Yahyalı" },
        new() { Id = 3816, ProvinceId = Kayseri, Name = "Yeşilhisar" },
    ];
}
