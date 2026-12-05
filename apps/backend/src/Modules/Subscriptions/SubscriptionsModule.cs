using Kcetas.Documents.Contracts;
using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Infrastructure.Persistence;
using Kcetas.Subscriptions.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Subscriptions;

// Tüketim noktaları (ve ileride abonelik sözleşmeleri).
// Auth ve Locations'a sadece Contracts üzerinden bağlı.
public static class SubscriptionsModule
{
    public static IMvcBuilder AddSubscriptionsModule(this IMvcBuilder mvc, IConfiguration configuration, string connectionString)
    {
        mvc.Services.AddDbContext<SubscriptionsDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", SubscriptionsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);
        mvc.Services.AddSingleton(DataMode.From(configuration[DataMode.ConfigKey]));

        // Diğer modüllerin tüketim noktaları hakkında sorduğu arayüz (bkz. Contracts/IConsumptionPoints).
        mvc.Services.AddScoped<IConsumptionPoints, ConsumptionPoints>();
        mvc.Services.AddScoped<ISubscriptionsForBilling, SubscriptionsForBilling>();
        mvc.Services.AddScoped<ISubscriberContacts, SubscriberContacts>();
        mvc.Services.AddScoped<ISubscriptionPower, SubscriptionPower>();
        mvc.Services.AddScoped<IDocumentOwner, SubscriberDocumentOwner>();
        mvc.Services.AddScoped<IDocumentOwner, SubscriptionDocumentOwner>();

        return mvc;
    }
}
