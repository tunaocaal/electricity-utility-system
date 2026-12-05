using Kcetas.Locations.Domain;

namespace Kcetas.Locations.Infrastructure.Persistence.Seed;

// KCETAŞ's service area is Kayseri: for now only the 16 districts of Kayseri. Id = plate
// code * 100 + sequence (3801, 3802...): fixed, readable and never clashes across
// provinces. Districts of another province are added here the same way (5801... for
// Sivas).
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
