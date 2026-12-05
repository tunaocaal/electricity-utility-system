using Kcetas.Complaints.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Complaints;

// Invoice objections, reading objections and consumer complaints (requirement "itirazlar_sikayetler").
public static class ComplaintsModule
{
    public static IMvcBuilder AddComplaintsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<ComplaintsDbContext>((sp, options) =>
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", ComplaintsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        return mvc;
    }
}
