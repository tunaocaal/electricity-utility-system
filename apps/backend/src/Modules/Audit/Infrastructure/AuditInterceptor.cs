using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Kcetas.Audit.Domain;
using Kcetas.Audit.Infrastructure.Persistence;
using Kcetas.Auth.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kcetas.Audit.Infrastructure;

// Bütün modüllerin DbContext'lerine takılan SaveChanges dinleyicisi. Modüller Audit'i tanımaz:
// AddDbContext'te DI'daki IInterceptor'ları eklerler, Audit modülü kayıtlıysa bu sınıf onların arasındadır.
//
// İki aşama:
//   SavingChanges (kayıttan ÖNCE): neyin değişeceğini ve eski değerleri yakala (kayıttan sonra eski değerler kaybolur).
//   SavedChanges  (kayıt BAŞARILI olunca): yeni değerleri (veritabanının ürettikleri dahil) ekle ve audit tablosuna yaz.
// Kayıt başarısız olursa hiçbir şey yazılmaz.
//
// Bilinçli ödünleşim: audit kaydı iş kaydından SONRA, ayrı bir işlemde yazılır. İş kaydı olup audit yazılamazsa
// hata loglanır (iş geri alınmaz). Tam atomik olması için her modülün kendi audit tablosu gerekirdi.
public sealed class AuditInterceptor(
    IHttpContextAccessor http,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<AuditInterceptor> logger) : SaveChangesInterceptor
{
    // Alan adları da camelCase (sözlük anahtarları varsayılanda olduğu gibi kalırdı: "FailedLoginCount").
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
        // Enum'lar adıyla: "status": { "old": "PendingConnection", "new": "Connectable" } (0 / 1 değil).
        Converters = { new JsonStringEnumConverter() }
    };

    // DbContext başına bekleyen değişiklikler (aynı anda birçok istek / DbContext olabilir).
    private readonly ConditionalWeakTable<DbContext, List<Pending>> _pending = new();

    private sealed record Pending(EntityEntry Entry, AuditAction Action, Dictionary<string, object?> OldValues);

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Capture(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        await WriteAsync(eventData.Context, ct);
        return await base.SavedChangesAsync(eventData, result, ct);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        WriteAsync(eventData.Context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is { } context) _pending.Remove(context);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken ct = default)
    {
        if (eventData.Context is { } context) _pending.Remove(context);
        return base.SaveChangesFailedAsync(eventData, ct);
    }

    private void Capture(DbContext? context)
    {
        // Audit'in kendi kaydı audit'lenmez (sonsuz döngü).
        if (context is null or AuditDbContext) return;

        var pending = new List<Pending>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            var action = entry.State switch
            {
                EntityState.Added => AuditAction.Added,
                EntityState.Modified => AuditAction.Modified,
                EntityState.Deleted => AuditAction.Deleted,
                _ => (AuditAction?)null
            };

            if (action is null) continue;

            var old = new Dictionary<string, object?>();

            if (action is AuditAction.Modified or AuditAction.Deleted)
            {
                foreach (var p in entry.Properties.Where(p => action == AuditAction.Deleted || p.IsModified))
                {
                    old[p.Metadata.Name] = p.OriginalValue;
                }
            }

            pending.Add(new Pending(entry, action.Value, old));
        }

        if (pending.Count > 0) _pending.AddOrUpdate(context, pending);
    }

    private async Task WriteAsync(DbContext? context, CancellationToken ct)
    {
        if (context is null or AuditDbContext || !_pending.TryGetValue(context, out var pending)) return;

        _pending.Remove(context);

        try
        {
            var httpContext = http.HttpContext;
            var userId = httpContext?.User.GetUserId();
            var ip = httpContext?.Connection.RemoteIpAddress?.ToString();
            var traceId = Activity.Current?.TraceId.ToString() ?? httpContext?.TraceIdentifier;
            var now = clock.GetUtcNow();

            var entries = pending.Select(p => AuditEntry.Create(
                now, userId, ip, traceId,
                p.Entry.Metadata.GetSchema() ?? p.Entry.Metadata.Model.GetDefaultSchema() ?? "",
                p.Entry.Metadata.GetTableName() ?? p.Entry.Metadata.ClrType.Name,
                string.Join(",", p.Entry.Metadata.FindPrimaryKey()!.Properties.Select(k => p.Entry.Property(k.Name).CurrentValue ?? p.OldValues.GetValueOrDefault(k.Name))),
                p.Action,
                Describe(p))).ToList();

            // Ayrı scope + ayrı DbContext: dinlediğimiz DbContext'in kaydı bitti, ona dokunmuyoruz.
            using var scope = scopes.CreateScope();
            var audit = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
            audit.Entries.AddRange(entries);
            await audit.SaveChangesAsync(ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Could not write {Count} audit entries.", pending.Count);
        }
    }

    private static string Describe(Pending p)
    {
        var changes = new Dictionary<string, object?>();

        foreach (var prop in p.Entry.Properties)
        {
            var name = prop.Metadata.Name;
            if (AuditMask.IsSkipped(name)) continue;

            switch (p.Action)
            {
                case AuditAction.Added:
                    changes[name] = AuditMask.Apply(name, prop.CurrentValue);
                    break;
                case AuditAction.Modified when p.OldValues.TryGetValue(name, out var old):
                    changes[name] = new { Old = AuditMask.Apply(name, old), New = AuditMask.Apply(name, prop.CurrentValue) };
                    break;
                case AuditAction.Deleted:
                    changes[name] = AuditMask.Apply(name, p.OldValues.GetValueOrDefault(name));
                    break;
            }
        }

        return JsonSerializer.Serialize(changes, Json);
    }
}
