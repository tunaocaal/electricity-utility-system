namespace Kcetas.Meters.Domain;

// Bir elektrik sayacı. Seri numarası benzersiz; her yeni sayaç depoda (InStock) başlar.
public sealed class Meter
{
    public const int SerialNumberMaxLength = 50;
    public const int BrandMaxLength = 50;
    public const int ModelMaxLength = 50;
    public const int MinManufactureYear = 1950;
    public const decimal MaxMultiplier = 10_000m;
    public const int SealNumberMaxLength = 30;

    public Guid Id { get; private set; }
    public string SerialNumber { get; private set; } = "";
    public string? Brand { get; private set; }
    public string? Model { get; private set; }
    public int ManufactureYear { get; private set; }
    public MeterPhase Phase { get; private set; }

    // Çarpan: okunan endeks bununla çarpılınca gerçek tüketim çıkar (akım trafolu sayaçlarda > 1).
    public decimal Multiplier { get; private set; }

    public MeterStatus Status { get; private set; }

    // Takılı olduğu tüketim noktası (Subscriptions modülü). Sadece Status = Installed iken dolu.
    // Başka modülün tablosu: yabancı anahtar yok, sadece Id.
    public Guid? ConsumptionPointId { get; private set; }
    public DateTimeOffset? InstalledAt { get; private set; }

    // Takılırken sayaca vurulan mühürün numarası (müdahale edilirse mühür kırılır). Sadece takılıyken dolu.
    public string? SealNumber { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // Kaydı oluşturan kullanıcı (Auth modülündeki User.Id). Başka modülün tablosu olduğu için
    // yabancı anahtar YOK: modüller birbirinin tablolarına bağlanmaz, sadece Id taşır.
    public Guid CreatedByUserId { get; private set; }

    private Meter() { }

    public static Meter Create(
        string serialNumber,
        string? brand,
        string? model,
        int manufactureYear,
        MeterPhase phase,
        decimal multiplier,
        Guid createdByUserId,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serialNumber);
        // Seri no karşılaştırması büyük/küçük harf duyarsız olsun: hepsini büyük harfle tut.
        serialNumber = serialNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(serialNumber.Length, SerialNumberMaxLength, nameof(serialNumber));

        brand = Optional(brand, BrandMaxLength, nameof(brand));
        model = Optional(model, ModelMaxLength, nameof(model));

        // Gelecek yılın sayacı olamaz (yıl sınırı "bugün"e göre, bu yüzden now parametre).
        ArgumentOutOfRangeException.ThrowIfLessThan(manufactureYear, MinManufactureYear);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(manufactureYear, now.Year);

        if (!Enum.IsDefined(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(multiplier);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(multiplier, MaxMultiplier);

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        }

        return new Meter
        {
            Id = Guid.CreateVersion7(),
            SerialNumber = serialNumber,
            Brand = brand,
            Model = model,
            ManufactureYear = manufactureYear,
            Phase = phase,
            Multiplier = multiplier,
            Status = MeterStatus.InStock,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    // Boş/boşluk -> null; değilse kırpılmış ve uzunluğu kontrol edilmiş değer.
    private static string? Optional(string? value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value.Length, maxLength, paramName);
        return value;
    }

    // Depodaki sayacı bir tüketim noktasına tak. Kural burada: sadece depodaki sayaç takılır.
    public void Install(Guid consumptionPointId, DateTimeOffset now, string? sealNumber = null)
    {
        sealNumber = string.IsNullOrWhiteSpace(sealNumber) ? null : sealNumber.Trim().ToUpperInvariant();
        if (sealNumber is { Length: > SealNumberMaxLength }) throw new ArgumentOutOfRangeException(nameof(sealNumber));

        if (consumptionPointId == Guid.Empty)
        {
            throw new ArgumentException("Consumption point is required.", nameof(consumptionPointId));
        }

        if (Status != MeterStatus.InStock)
        {
            throw new InvalidOperationException($"Only a meter in stock can be installed (status: {Status}).");
        }

        Status = MeterStatus.Installed;
        ConsumptionPointId = consumptionPointId;
        InstalledAt = now;
        SealNumber = sealNumber;
    }

    // Takılı sayaca yeni mühür (kesme / açma işlemlerinde).
    public void Reseal(string sealNumber)
    {
        if (Status != MeterStatus.Installed) throw new InvalidOperationException("Only an installed meter can be sealed.");
        ArgumentException.ThrowIfNullOrWhiteSpace(sealNumber);
        sealNumber = sealNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sealNumber.Length, SealNumberMaxLength, nameof(sealNumber));
        SealNumber = sealNumber;
    }

    // Takılı sayacı sök. Sökülen sayaç depoya değil "Removed" durumuna geçer
    // (test/kontrol edilmeden yeniden takılmasın).
    public void Remove()
    {
        if (Status != MeterStatus.Installed)
        {
            throw new InvalidOperationException($"Only an installed meter can be removed (status: {Status}).");
        }

        Status = MeterStatus.Removed;
        ConsumptionPointId = null;
        InstalledAt = null;
        SealNumber = null;
    }
}
