using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Domain;

// Unit prices and rates of a consumer group, valid from a date.
// Requirement 10.2: tariff and tax rates are not hard-coded; they live in this table. When a price changes
// the old row is not modified; a new row with a new ValidFrom is added (past invoices keep the old price).
// || NOTE: The values are for TRAINING/SIMULATION; they are not real EPDK tariffs.
public sealed class TariffRate
{
    public const decimal MaxUnitPrice = 1000m;   // TL/kWh
    public const decimal MaxRate = 1m;           // %100

    public Guid Id { get; private set; }
    public ConsumerGroup ConsumerGroup { get; private set; }
    public DateOnly ValidFrom { get; private set; }

    // TL/kWh
    public decimal EnergyUnitPrice { get; private set; }
    public decimal DistributionUnitPrice { get; private set; }

    // Oranlar 0..1 (0.05 = %5).
    public decimal ConsumptionTaxRate { get; private set; }   // electricity consumption tax: on (energy + distribution)
    public decimal VatRate { get; private set; }              // VAT: on (energy + distribution + consumption tax)

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private TariffRate() { }

    public static TariffRate Create(
        ConsumerGroup consumerGroup,
        DateOnly validFrom,
        decimal energyUnitPrice,
        decimal distributionUnitPrice,
        decimal consumptionTaxRate,
        decimal vatRate,
        Guid createdByUserId,
        DateTimeOffset now,
        Guid? id = null)   // fixed Id for seed data only (so the migration does not change on every build)
    {
        if (!Enum.IsDefined(consumerGroup)) throw new ArgumentOutOfRangeException(nameof(consumerGroup));

        Price(energyUnitPrice, nameof(energyUnitPrice));
        Price(distributionUnitPrice, nameof(distributionUnitPrice));
        Rate(consumptionTaxRate, nameof(consumptionTaxRate));
        Rate(vatRate, nameof(vatRate));

        return new TariffRate
        {
            Id = id ?? Guid.CreateVersion7(),
            ConsumerGroup = consumerGroup,
            ValidFrom = validFrom,
            EnergyUnitPrice = energyUnitPrice,
            DistributionUnitPrice = distributionUnitPrice,
            ConsumptionTaxRate = consumptionTaxRate,
            VatRate = vatRate,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        };
    }

    private static void Price(decimal value, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value, name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxUnitPrice, name);
    }

    private static void Rate(decimal value, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value, name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxRate, name);
    }
}
