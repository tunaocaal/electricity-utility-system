namespace Kcetas.Locations.Domain;

// Bir ilçe; ProvinceId ile bağlı olduğu ili gösterir.
// Id'yi biz veririz (plaka * 100 + sıra, örn. 3801), bkz. DistrictSeed.
public sealed class District
{
    public const int NameMaxLength = 50;

    public int Id { get; private set; }
    public int ProvinceId { get; private set; }
    public string Name { get; private set; } = "";

    // Sadece EF Core için.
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
