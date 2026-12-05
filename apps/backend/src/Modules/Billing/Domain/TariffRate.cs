using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Domain;

// Bir tüketici grubunun, bir tarihten itibaren geçerli birim bedelleri ve oranları.
// Gereksinim 10.2: tarife ve vergi oranları koda gömülmez, bu tabloda durur. Fiyat değişince
// eski satır değiştirilmez; yeni ValidFrom'lu yeni satır eklenir (geçmiş faturalar eski fiyatla kalır).
//
// DİKKAT: Değerler EĞİTİM/SİMÜLASYON amaçlı; gerçek EPDK tarifeleri değildir.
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
    public decimal ConsumptionTaxRate { get; private set; }   // elektrik tüketim vergisi: (enerji + dağıtım) üzerinden
    public decimal VatRate { get; private set; }              // KDV: (enerji + dağıtım + tüketim vergisi) üzerinden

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
        Guid? id = null)   // sadece seed verisi için sabit Id (migration her derlemede değişmesin)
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
