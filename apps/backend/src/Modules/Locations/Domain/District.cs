namespace Kcetas.Locations.Domain;

// A district; ProvinceId points to its province. We assign the Id (plate code *
// 100 + sequence, e.g. 3801), see DistrictSeed.
public sealed class District
{
    public const int NameMaxLength = 50;

    public int Id { get; private set; }
    public int ProvinceId { get; private set; }
    public string Name { get; private set; } = "";

    // For EF Core only.
    private District() { }

    public static District Create(int id, int provinceId, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        ArgumentOutOfRangeException.ThrowIfLessThan(provinceId, Province.MinId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(provinceId, Province.MaxId);

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, NameMaxLength, nameof(name));

        return new District
        {
            Id = id,
            ProvinceId = provinceId,
            Name = name
        };
    }
}
