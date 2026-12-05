namespace Kcetas.Locations.Features;

// API'den dışarı çıkan il. Entity'yi (Province) değil bunu döndürürüz:
// Province'a ileride iç kullanım için bir alan eklenirse API'ye kendiliğinden sızmaz.
// Hem liste hem tek il endpoint'i kullanacağı için Features'ın kökünde duruyor.
public sealed record ProvinceResponse(int Id, string Name);
