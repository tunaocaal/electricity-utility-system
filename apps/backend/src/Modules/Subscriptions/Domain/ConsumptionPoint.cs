namespace Kcetas.Subscriptions.Domain;

// Tüketim noktası (tesisat): elektriğin kullanıldığı fiziksel yer, yani bir adres.
// Sayaç buraya takılır, abonelik sözleşmesi buraya yapılır; kiracı değişse de nokta aynı kalır.
public sealed class ConsumptionPoint
{
    public const int NeighborhoodMaxLength = 100;
    public const int BuildingNoMaxLength = 20;
    public const int UnitNoMaxLength = 20;
    public const int AddressLineMaxLength = 500;
    public const decimal MaxConnectionPowerKw = 100_000m;

    public Guid Id { get; private set; }

    // Locations modülündeki ilçe. Başka modül olduğu için yabancı anahtar yok;
    // oluştururken IDistricts ile varlığı kontrol ediliyor.
    public int DistrictId { get; private set; }

    public string Neighborhood { get; private set; } = "";
    public string? BuildingNo { get; private set; }
    public string? UnitNo { get; private set; }
    public string AddressLine { get; private set; } = "";

    // Sözleşme gücü (kW): bu noktanın şebekeden çekebileceği en yüksek güç.
    public decimal ConnectionPowerKw { get; private set; }

    public ConsumerGroup ConsumerGroup { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private ConsumptionPoint() { }

    public static ConsumptionPoint Create(
        int districtId,
        string neighborhood,
        string? buildingNo,
        string? unitNo,
        string addressLine,
        decimal connectionPowerKw,
        ConsumerGroup consumerGroup,
        Guid createdByUserId,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(districtId);

        neighborhood = Required(neighborhood, NeighborhoodMaxLength, nameof(neighborhood));
        buildingNo = Optional(buildingNo, BuildingNoMaxLength, nameof(buildingNo));
        unitNo = Optional(unitNo, UnitNoMaxLength, nameof(unitNo));
        addressLine = Required(addressLine, AddressLineMaxLength, nameof(addressLine));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(connectionPowerKw);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(connectionPowerKw, MaxConnectionPowerKw);

        if (!Enum.IsDefined(consumerGroup))
        {
            throw new ArgumentOutOfRangeException(nameof(consumerGroup));
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        return new ConsumptionPoint
        {
            Id = Guid.CreateVersion7(),
            DistrictId = districtId,
            Neighborhood = neighborhood,
            BuildingNo = buildingNo,
            UnitNo = unitNo,
            AddressLine = addressLine,
            ConnectionPowerKw = connectionPowerKw,
            ConsumerGroup = consumerGroup,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    private static string Required(string value, int maxLength, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        value = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value.Length, maxLength, paramName);
        return value;
    }

    private static string? Optional(string? value, int maxLength, string paramName)
    {
        return string.IsNullOrWhiteSpace(value) ? null : Required(value, maxLength, paramName);
    }
}
