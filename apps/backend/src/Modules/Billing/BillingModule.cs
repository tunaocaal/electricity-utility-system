using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Billing;

// Tarifeler ve faturalar. Subscriptions (sözleşme, tüketici grubu) ve Meters (okumalar) modüllerine
// sadece Contracts üzerinden bağlı.
public static class BillingModule
{
    public static IMvcBuilder AddBillingModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<BillingDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        return mvc;
    }
}
