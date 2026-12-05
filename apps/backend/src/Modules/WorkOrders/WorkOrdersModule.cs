using Kcetas.Documents.Contracts;
using Kcetas.WorkOrders.Contracts;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Kcetas.WorkOrders.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.WorkOrders;

// Saha iş emirleri. Auth (personel), Subscriptions (tüketim noktası) ve Meters (sayaç işlemleri)
// modüllerine sadece Contracts üzerinden bağlı.
public static class WorkOrdersModule
{
    public static IMvcBuilder AddWorkOrdersModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<WorkOrdersDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", WorkOrdersDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // Diğer modüllerin iş emri açması / sorması (bkz. Contracts).
        mvc.Services.AddScoped<WorkOrderRequests>();
        mvc.Services.AddScoped<IWorkOrderRequests>(sp => sp.GetRequiredService<WorkOrderRequests>());
        mvc.Services.AddScoped<IOpenWorkOrders>(sp => sp.GetRequiredService<WorkOrderRequests>());
        mvc.Services.AddScoped<IDocumentOwner, WorkOrderDocumentOwner>();

        return mvc;
    }
}
