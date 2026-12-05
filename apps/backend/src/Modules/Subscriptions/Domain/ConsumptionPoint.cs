using Kcetas.Subscriptions.Contracts;
namespace Kcetas.Subscriptions.Domain;

// Tüketim noktasının yaşam döngüsü (gereksinim dokümanı 3.1).
//   PendingConnection --(bağlantı onayı)--> Connectable --(sözleşme aktif)--> Active
//   Active --(sözleşme feshedildi)--> Passive --(yeni sözleşme aktif)--> Active
//   PendingConnection / Connectable / Passive --(kapat)--> Closed (son durum)
public enum ConsumptionPointStatus
{
    PendingConnection,  // bağlantı bekliyor: kayıt var, şebekeye bağlanması onaylanmadı
    Connectable,        // bağlanabilir: sözleşme yapılabilir
    Active,             // aktif sözleşmesi var
    Passive,            // sözleşmesi bitti, yeni sözleşme bekliyor
    Closed              // kapatıldı (yıkım, birleştirme...): bir daha kullanılmaz
}

// Tüketim noktası (tesisat): elektriğin kullanıldığı fiziksel yer, yani bir adres.
// Sayaç buraya takılır, abonelik sözleşmesi buraya yapılır; kiracı değişse de nokta aynı kalır.
public sealed class ConsumptionPoint
{
    public const int UniqueCodeMaxLength = 20;
    public const int NeighborhoodMaxLength = 100;
    public const int BuildingNoMaxLength = 20;
    public const int UnitNoMaxLength = 20;
    public const int AddressLineMaxLength = 500;
    public const decimal MaxConnectionPowerKw = 100_000m;

    public Guid Id { get; private set; }

    // Tekil kod: dağıtım şirketinin her tüketim noktasına verdiği benzersiz kod (PYS kaydı, entegrasyonlar).
    // Dışarıdan gelirse o kaydedilir; gelmezse veritabanı bir sequence'ten üretir (Create'te null kalır,
    // kaydedilince dolar). Bir kez verildikten sonra DEĞİŞMEZ: bunu değiştiren bir metot yok.
    public string UniqueCode { get; private set; } = null!;

    public ConsumptionPointStatus Status { get; private set; }

    // Bağlantının onaylandığı an: bu noktadaki sözleşmeler bu tarihten önce başlayamaz (ABN-07).
    public DateTimeOffset? ConnectionApprovedAt { get; private set; }

    // Locations modülündeki ilçe. Başka modül olduğu için yabancı anahtar yok;
    // oluştururken IDistricts ile varlığı kontrol ediliyor.
    public int DistrictId { get; private set; }

    public string Neighborhood { get; private set; } = "";
    public string? BuildingNo { get; private set; }
    public string? UnitNo { get; private set; }
    public string AddressLine { get; private set; } = "";

    // Saha planlama/rota için; isteğe bağlı ama ikisi birlikte verilir.
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }

    // Sözleşme gücü (kW): bu noktanın şebekeden çekebileceği en yüksek güç.
    public decimal ConnectionPowerKw { get; private set; }

    public ConsumerGroup ConsumerGroup { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private ConsumptionPoint() { }

    public static ConsumptionPoint Create(
        string? uniqueCode,
        int districtId,
        string neighborhood,
        string? buildingNo,
        string? unitNo,
        string addressLine,
        decimal? latitude,
        decimal? longitude,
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

        uniqueCode = Optional(uniqueCode, UniqueCodeMaxLength, nameof(uniqueCode))?.ToUpperInvariant();

        if (latitude is null != longitude is null)
        {
            throw new ArgumentException("Latitude and longitude must be given together.", nameof(latitude));
        }

        if (latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));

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
            UniqueCode = uniqueCode!,
            Status = ConsumptionPointStatus.PendingConnection,
            DistrictId = districtId,
            Neighborhood = neighborhood,
            BuildingNo = buildingNo,
            UnitNo = unitNo,
            AddressLine = addressLine,
            Latitude = latitude,
            Longitude = longitude,
            ConnectionPowerKw = connectionPowerKw,
            ConsumerGroup = consumerGroup,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // Yeni bir sözleşme yapılabilir mi? (Active'de zaten sözleşme var, Closed kapalı.)
    public bool CanStartSubscription => Status is ConsumptionPointStatus.Connectable or ConsumptionPointStatus.Passive;

    // Bağlantı onaylandı (saha keşfi / teknik uygunluk).
    public void ApproveConnection(DateTimeOffset now)
    {
        Transition(ConsumptionPointStatus.Connectable, ConsumptionPointStatus.PendingConnection);
        ConnectionApprovedAt = now;
    }

    // Sözleşme aktif oldu. Sadece Subscription akışı çağırır.
    public void Activate()
    {
        Transition(ConsumptionPointStatus.Active, ConsumptionPointStatus.Connectable, ConsumptionPointStatus.Passive);
    }

    // Sözleşme feshedildi.
    public void Deactivate()
    {
        Transition(ConsumptionPointStatus.Passive, ConsumptionPointStatus.Active);
    }

    // Aktif sözleşmesi olan nokta kapatılamaz (önce fesih).
    public void Close()
    {
        Transition(ConsumptionPointStatus.Closed,
            ConsumptionPointStatus.PendingConnection, ConsumptionPointStatus.Connectable, ConsumptionPointStatus.Passive);
    }

    // Durum makinesi tek yerde: "to"ya sadece "from" listesindeki durumlardan geçilebilir.
    private void Transition(ConsumptionPointStatus to, params ConsumptionPointStatus[] from)
    {
        if (!from.Contains(Status))
        {
            throw new InvalidOperationException($"Consumption point cannot go from {Status} to {to}.");
        }

        Status = to;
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
