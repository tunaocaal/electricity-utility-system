using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kcetas.Auth.Infrastructure;

// Tavuk-yumurta sorunu: kullanıcıyı sadece admin oluşturabilir, peki ilk admini kim oluşturur?
// Cevap: uygulama açılırken bu sınıf. Veritabanında HİÇ Admin yoksa .env'deki
// ADMIN_EMAIL + ADMIN_PASSWORD ile bir tane oluşturur. En az bir Admin varsa hiçbir şey yapmaz:
// .env'deki e-posta değişse bile ikinci bir admin açılmaz, mevcut adminin şifresi de değişmez.
public sealed class AdminBootstrapper(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IPasswordHasher<User> passwordHasher,
    TimeProvider clock,
    ILogger<AdminBootstrapper> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        // Hosted service uygulama boyunca yaşar (singleton); DbContext ise kısa ömürlü (scoped).
        // Bu yüzden DbContext'i kendi açtığımız bir scope'tan alıyoruz.
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        if (await db.Users.AnyAsync(x => x.Role == UserRole.Admin, ct))
        {
            return;
        }

        var email = configuration["ADMIN_EMAIL"];
        var password = configuration["ADMIN_PASSWORD"];

        // Admin yok ve oluşturacak bilgi de yok: uygulama çalışsın ama durumu yüksek sesle söyle,
        // çünkü bu hâlde kimse kullanıcı oluşturamaz.
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("There is no admin user and ADMIN_EMAIL/ADMIN_PASSWORD are not set: nobody can create users.");
            return;
        }

        if (password.Length < PasswordRules.MinLength)
        {
            throw new InvalidOperationException($"ADMIN_PASSWORD must be at least {PasswordRules.MinLength} characters.");
        }

        var normalized = email.Trim().ToLowerInvariant();

        // Bu e-posta Staff olarak zaten kayıtlıysa onu sessizce Admin yapmayız (yetki yükseltme
        // bilinçli bir karar olmalı); ADMIN_EMAIL'i başka bir adresle değiştirmek gerekir.
        if (await db.Users.AnyAsync(x => x.Email == normalized, ct))
        {
            logger.LogWarning("There is no admin user, but {Email} already exists as a non-admin. Set ADMIN_EMAIL to another address.", normalized);
            return;
        }

        var admin = User.Create(normalized, passwordHasher.HashPassword(null!, password), UserRole.Admin, clock.GetUtcNow());

        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("No admin user found; created {Email}.", normalized);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
