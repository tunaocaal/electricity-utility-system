namespace Kcetas.Locations.Features;

// API'den dışarı çıkan ilçe (entity'yi değil bunu döndürürüz, bkz. ProvinceResponse).
public sealed record DistrictResponse(int Id, int ProvinceId, string Name);
