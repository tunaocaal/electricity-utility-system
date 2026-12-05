using Kcetas.Audit.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Audit.Infrastructure.Persistence;

public class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public const string Schema = "audit";

    public DbSet<AuditEntry> Entries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.ToTable("audit_log");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
            entity.Property(x => x.TraceId).HasColumnName("trace_id").HasMaxLength(64);
            entity.Property(x => x.Schema).HasColumnName("schema_name").HasMaxLength(64);
            entity.Property(x => x.Table).HasColumnName("table_name").HasMaxLength(64);
            entity.Property(x => x.EntityId).HasColumnName("entity_id").HasMaxLength(200);
            entity.Property(x => x.Action).HasColumnName("action").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Changes).HasColumnName("changes").HasColumnType("jsonb");

            // "Bu kaydın geçmişi" ve "bu kullanıcının işlemleri" sorguları.
            entity.HasIndex(x => new { x.Schema, x.Table, x.EntityId, x.OccurredAt });
            entity.HasIndex(x => new { x.UserId, x.OccurredAt });
            entity.HasIndex(x => x.OccurredAt);
        });
    }
}
