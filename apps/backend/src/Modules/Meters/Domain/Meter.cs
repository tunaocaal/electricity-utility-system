namespace Kcetas.Meters.Domain;

// An electricity meter. The serial number is unique; every new meter starts in stock (InStock).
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

    // Multiplier: the read index times this is the real consumption (> 1 for current-transformer meters).
    public decimal Multiplier { get; private set; }

    public MeterStatus Status { get; private set; }

    // The consumption point it is installed at (Subscriptions module). Set only while Status =
    // Installed. Another module's table: no foreign key, only the Id.
    public Guid? ConsumptionPointId { get; private set; }
    public DateTimeOffset? InstalledAt { get; private set; }

    // Number of the seal put on the meter at installation (tampering breaks the seal). Set only while installed.
    public string? SealNumber { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // The user who created the record (User.Id in the Auth module). Another module's table,
    // so there is NO foreign key: modules do not link to each other's tables, they only carry
    // Ids.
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
        // Serial number comparison is case-insensitive: store everything upper-case.
        serialNumber = serialNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(serialNumber.Length, SerialNumberMaxLength, nameof(serialNumber));

        brand = Optional(brand, BrandMaxLength, nameof(brand));
        model = Optional(model, ModelMaxLength, nameof(model));

        // A meter cannot be from next year (the year limit depends on "today", hence the now parameter).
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

    // Empty/whitespace -> null; otherwise the trimmed value with its length checked.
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

    // Install a meter from stock at a consumption point. The rule lives here: only a meter in stock can be installed.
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

    // A new seal on the installed meter (disconnection / reconnection).
    public void Reseal(string sealNumber)
    {
        if (Status != MeterStatus.Installed) throw new InvalidOperationException("Only an installed meter can be sealed.");
        ArgumentException.ThrowIfNullOrWhiteSpace(sealNumber);
        sealNumber = sealNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sealNumber.Length, SealNumberMaxLength, nameof(sealNumber));
        SealNumber = sealNumber;
    }

    // Remove the installed meter. A removed meter goes to "Removed", not back
    // to stock (it must not be reinstalled before being tested).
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
