using Kcetas.WorkOrders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.WorkOrders;

// Saha iş emirleri. Auth (personel), Subscriptions (tüketim noktası) ve Meters (sayaç işlemleri)
// modüllerine sadece Contracts üzerinden bağlı.
public static class WorkOrdersModule
{
    public static IMvcBuilder AddWorkOrdersModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<WorkOrdersDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", WorkOrdersDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        return mvc;
    }
}
