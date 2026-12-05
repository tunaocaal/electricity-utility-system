using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kcetas.Auth;

// Kullanıcılar ve giriş. Diğer modüller buna sadece Kcetas.Auth.Contracts üzerinden bağlanır.
public static class AuthModule
{
    public static IMvcBuilder AddAuthModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<AuthDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", AuthDbContext.Schema)));

        return mvc;
    }
}
