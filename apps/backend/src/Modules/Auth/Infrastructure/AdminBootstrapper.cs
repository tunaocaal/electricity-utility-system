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
// Cevap: uygulama açılırken bu sınıf. .env'de ADMIN_EMAIL + ADMIN_PASSWORD varsa ve o e-postayla
// kimse yoksa bir Admin oluşturur. Varsa dokunmaz (şifresini de değiştirmez).
public sealed class AdminBootstrapper(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IPasswordHasher<User> passwordHasher,
    TimeProvider clock,
    ILogger<AdminBootstrapper> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        var email = configuration["ADMIN_EMAIL"];
        var password = configuration["ADMIN_PASSWORD"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("ADMIN_EMAIL/ADMIN_PASSWORD not set; skipping admin bootstrap.");
            return;
        }

        if (password.Length < PasswordRules.MinLength)
        {
            throw new InvalidOperationException($"ADMIN_PASSWORD must be at least {PasswordRules.MinLength} characters.");
        }

        // Hosted service uygulama boyunca yaşar (singleton); DbContext ise kısa ömürlü (scoped).
        // Bu yüzden DbContext'i kendi açtığımız bir scope'tan alıyoruz.
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        var normalized = email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(x => x.Email == normalized, ct))
        {
            return;
        }

        var admin = User.Create(normalized, passwordHasher.HashPassword(null!, password), UserRole.Admin, clock.GetUtcNow());

        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created admin user {Email}.", normalized);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
