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

// Tarifeler ve faturalar. Subscriptions (sözleşme, tüketici grubu) ve Meters (okumalar) modüllerine
// sadece Contracts üzerinden bağlı.
public static class BillingModule
{
    public static IMvcBuilder AddBillingModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<BillingDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // Entegrasyon outbox'ı: mock dış sistem (tek örnek, durumu bellekte), gönderici ve arka plan işçisi.
        mvc.Services.AddSingleton<MockIntegrationClient>();
        mvc.Services.AddSingleton<IIntegrationClient>(sp => sp.GetRequiredService<MockIntegrationClient>());
        mvc.Services.AddScoped<OutboxDispatcher>();
        mvc.Services.AddHostedService<OutboxWorker>();

        // Diğer modüllerin sorduğu / bildirdiği arayüzler (bkz. Contracts).
        mvc.Services.AddScoped<IDebts, Debts>();
        mvc.Services.AddScoped<IInvoiceLookup, InvoiceLookup>();
        mvc.Services.AddScoped<IServiceCharges, ServiceCharges>();
        mvc.Services.AddScoped<IClosingInvoices, ClosingInvoices>();
        mvc.Services.AddScoped<InvoiceFactory>();

        return mvc;
    }
}
