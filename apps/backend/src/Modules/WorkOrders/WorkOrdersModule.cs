using Kcetas.Documents.Contracts;
using Kcetas.WorkOrders.Contracts;
using Kcetas.WorkOrders.Infrastructure.Persistence;
using Kcetas.WorkOrders.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.WorkOrders;

// Field work orders. Depends on Auth (staff), Subscriptions (consumption point), Meters (meter
// operations), Billing and others only through their Contracts.
public static class WorkOrdersModule
{
    public static IMvcBuilder AddWorkOrdersModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<WorkOrdersDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", WorkOrdersDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // Other modules opening / asking about work orders (see Contracts).
        mvc.Services.AddScoped<WorkOrderRequests>();
        mvc.Services.AddScoped<IWorkOrderRequests>(sp => sp.GetRequiredService<WorkOrderRequests>());
        mvc.Services.AddScoped<IOpenWorkOrders>(sp => sp.GetRequiredService<WorkOrderRequests>());
        mvc.Services.AddScoped<IDocumentOwner, WorkOrderDocumentOwner>();

        return mvc;
    }
}
