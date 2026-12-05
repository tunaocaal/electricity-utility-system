using Kcetas.Billing.Domain;
using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Infrastructure.Persistence;

// Initial tariffs (valid from 2026-01-01). SIMULATION values, not a real EPDK tariff. The Ids are
// fixed: HasData must see the same data on every build, otherwise it generates a new migration each
// time.
public static class TariffSeed
{
    private static readonly DateOnly From = new(2026, 1, 1);
    private static readonly DateTimeOffset At = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly TariffRate[] All =
    [
        // group                         energy  distrib. cons. tax  VAT
        Rate(ConsumerGroup.Residential,  "0193a000-0000-7000-8000-000000000001", 1.8000m, 0.9500m, 0.01m, 0.20m),
        Rate(ConsumerGroup.Commercial,   "0193a000-0000-7000-8000-000000000002", 2.6000m, 1.1000m, 0.05m, 0.20m),
        Rate(ConsumerGroup.Industrial,   "0193a000-0000-7000-8000-000000000003", 2.3000m, 0.8000m, 0.05m, 0.20m),
        Rate(ConsumerGroup.Agricultural, "0193a000-0000-7000-8000-000000000004", 2.1000m, 0.9000m, 0.05m, 0.20m),
        Rate(ConsumerGroup.Lighting,     "0193a000-0000-7000-8000-000000000005", 2.4000m, 0.9500m, 0.05m, 0.20m),
    ];

    private static TariffRate Rate(ConsumerGroup group, string id, decimal energy, decimal distribution, decimal tax, decimal vat) =>
        TariffRate.Create(group, From, energy, distribution, tax, vat, Guid.Empty, At, Guid.Parse(id));
}
