using Kcetas.Billing.Contracts;
using Kcetas.Billing.Features.CreateInvoice;
using Kcetas.Billing.Infrastructure.Integration;
using Kcetas.Billing.Integration;
using Kcetas.Billing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Billing;

// Tariffs and invoices. Depends on Subscriptions (contract, consumer group) and Meters (readings)
// only through Contracts.
public static class BillingModule
{
    public static IMvcBuilder AddBillingModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<BillingDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // Integration outbox: mock external system (single instance, state in memory), dispatcher and background worker.
        mvc.Services.AddSingleton<MockIntegrationClient>();
        mvc.Services.AddSingleton<IIntegrationClient>(sp => sp.GetRequiredService<MockIntegrationClient>());
        mvc.Services.AddScoped<OutboxDispatcher>();
        mvc.Services.AddHostedService<OutboxWorker>();

        // Interfaces other modules query / notify (see Contracts).
        mvc.Services.AddScoped<IDebts, Debts>();
        mvc.Services.AddScoped<IInvoiceLookup, InvoiceLookup>();
        mvc.Services.AddScoped<IServiceCharges, ServiceCharges>();
        mvc.Services.AddScoped<IClosingInvoices, ClosingInvoices>();
        mvc.Services.AddScoped<InvoiceFactory>();

        return mvc;
    }
}
