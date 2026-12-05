using Kcetas.Locations.Contracts;
using Kcetas.Locations.Infrastructure.Persistence;
using Kcetas.Locations.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Kcetas.Locations;

public static class LocationsModule
{
    public static IMvcBuilder AddLocationsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<LocationsDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                // The record of applied migrations is also kept in the module's own schema.
                npgsql.MigrationsHistoryTable("__ef_migrations_history", LocationsDbContext.Schema)));

        // The interface other modules use to ask Locations (see Contracts/IDistricts).
        mvc.Services.AddScoped<IDistricts, Districts>();

        return mvc;
    }
}
