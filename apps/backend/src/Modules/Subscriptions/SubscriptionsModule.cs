using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Kcetas.Subscriptions.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Subscriptions;

// Tüketim noktaları (ve ileride abonelik sözleşmeleri).
// Auth ve Locations'a sadece Contracts üzerinden bağlı.
public static class SubscriptionsModule
{
    public static IMvcBuilder AddSubscriptionsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<SubscriptionsDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", SubscriptionsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // Diğer modüllerin tüketim noktaları hakkında sorduğu arayüz (bkz. Contracts/IConsumptionPoints).
        mvc.Services.AddScoped<IConsumptionPoints, ConsumptionPoints>();
        mvc.Services.AddScoped<ISubscriptionsForBilling, SubscriptionsForBilling>();

        return mvc;
    }
}
