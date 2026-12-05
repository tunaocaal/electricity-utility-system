using Kcetas.Locations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kcetas.Locations;

public static class LocationsModule
{
    public static IMvcBuilder AddLocationsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<LocationsDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                // Uygulanan migration'ların kaydı da modülün kendi şemasında tutulur.
                npgsql.MigrationsHistoryTable("__ef_migrations_history", LocationsDbContext.Schema)));

        return mvc;
    }
}
