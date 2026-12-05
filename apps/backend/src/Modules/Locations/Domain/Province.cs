namespace Kcetas.Locations.Domain;

// A province. Id = plate code (1-81). Cannot be changed from outside: the only
// way to create one is Create, which holds the rules.
public sealed class Province
{
    public const int MinId = 1;
    public const int MaxId = 81;
    public const int NameMaxLength = 50;

    public int Id { get; private set; }
    public string Name { get; private set; } = "";

    // For EF Core only: used to build the object when reading from the database.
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
