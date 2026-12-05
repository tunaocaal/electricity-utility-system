using Kcetas.Locations.Contracts;
using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Locations.Integration;

// IDistricts'in uygulaması. "internal": Locations dışından görünmez; diğer modüller
// sadece arayüzü (Contracts) bilir, bu sınıfı DI verir.
internal sealed class Districts(LocationsDbContext db) : IDistricts
{
    public Task<DistrictInfo?> FindAsync(int districtId, CancellationToken ct)
    {
        return db.Districts
            .Where(x => x.Id == districtId)
            .Select(x => new DistrictInfo(x.Id, x.ProvinceId, x.Name))
            .FirstOrDefaultAsync(ct);
    }
}
