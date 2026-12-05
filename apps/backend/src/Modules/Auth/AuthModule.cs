using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Auth;

// Kullanıcılar ve giriş. Diğer modüller buna sadece Kcetas.Auth.Contracts üzerinden bağlanır.
public static class AuthModule
{
    public static IMvcBuilder AddAuthModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<AuthDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", AuthDbContext.Schema)));

        // Şifre hash'leme: ASP.NET Core'un hazır PasswordHasher'ı (ek paket gerekmez).
        mvc.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        // "Şu an saat kaç?" sorusu tek yerden: testte sabit bir saatle değiştirilebilir.
        mvc.Services.TryAddSingleton(TimeProvider.System);

        return mvc;
    }
}
