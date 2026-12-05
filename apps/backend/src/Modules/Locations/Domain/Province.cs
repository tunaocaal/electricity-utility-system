namespace Kcetas.Locations.Domain;

// Bir il. Id = plaka kodu (1-81).
// Dışarıdan değiştirilemez: tek oluşturma yolu Create, kurallar da orada.
public sealed class Province
{
    public const int MinId = 1;
    public const int MaxId = 81;
    public const int NameMaxLength = 50;

    public int Id { get; private set; }
    public string Name { get; private set; } = "";

    // Sadece EF Core için: veritabanından okurken nesneyi bununla oluşturur.
    private Province() { }

    public static Province Create(int id, string name)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, MinId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, MaxId);

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, NameMaxLength, nameof(name));

        return new Province
        {
            Id = id,
            Name = name
        };
    }
}
