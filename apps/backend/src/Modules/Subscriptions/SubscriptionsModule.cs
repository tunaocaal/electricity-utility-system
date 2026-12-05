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

// Subscribers, consumption points and subscription contracts. Depends on other
// modules only through their Contracts.
public static class SubscriptionsModule
{
    public static IMvcBuilder AddSubscriptionsModule(this IMvcBuilder mvc, IConfiguration configuration, string connectionString)
    {
        mvc.Services.AddDbContext<SubscriptionsDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", SubscriptionsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);
        mvc.Services.AddSingleton(DataMode.From(configuration[DataMode.ConfigKey]));

        // The interface other modules use to ask about consumption points (see Contracts/IConsumptionPoints).
        mvc.Services.AddScoped<IConsumptionPoints, ConsumptionPoints>();
        mvc.Services.AddScoped<ISubscriptionsForBilling, SubscriptionsForBilling>();
        mvc.Services.AddScoped<ISubscriberContacts, SubscriberContacts>();
        mvc.Services.AddScoped<ISubscriptionPower, SubscriptionPower>();
        mvc.Services.AddScoped<IDocumentOwner, SubscriberDocumentOwner>();
        mvc.Services.AddScoped<IDocumentOwner, SubscriptionDocumentOwner>();

        return mvc;
    }
}
