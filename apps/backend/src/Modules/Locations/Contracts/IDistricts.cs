namespace Kcetas.Locations.Contracts;

// Locations modülünün diğer modüllere açtığı soru: "bu ilçe var mı, neyin nesi?"
// Diğer modüller locations şemasını hiç sorgulamaz; Locations'a bu arayüzle sorar.
// Uygulaması Locations içinde (Integration/Districts.cs), kaydı LocationsModule'de.
public interface IDistricts
{
    // İlçe yoksa null.
    Task<DistrictInfo?> FindAsync(int districtId, CancellationToken ct);
}

// Dışarıya verilen bilgi: entity (District) değil, sadece gerekenler.
public sealed record DistrictInfo(int Id, int ProvinceId, string Name);
