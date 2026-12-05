using Kcetas.Locations.Infrastructure.Persistence.Seed;

namespace Kcetas.Locations.Tests.Infrastructure;

// No typos in the seed lists (missing province, duplicate Id, district linked to the wrong province).
public class SeedTests
{
    [Fact]
    public void Provinces_are_exactly_plate_codes_1_to_81()
    {
        var ids = ProvinceSeed.All.Select(x => x.Id).Order();

        Assert.Equal(Enumerable.Range(1, 81), ids);
    }

    [Fact]
    public void Province_names_are_unique()
    {
        var names = ProvinceSeed.All.Select(x => x.Name).ToList();

        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Fact]
    public void District_ids_are_unique()
    {
        var ids = DistrictSeed.All.Select(x => x.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Every_district_id_starts_with_its_plate_code()
    {
        Assert.All(DistrictSeed.All, d => Assert.Equal(d.ProvinceId, d.Id / 100));
    }

    [Fact]
    public void Kayseri_has_its_16_districts()
    {
        Assert.Equal(16, DistrictSeed.All.Count(x => x.ProvinceId == 38));
    }
}
