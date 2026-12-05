using Kcetas.Settings.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Settings.Infrastructure.Persistence;

public class SettingsDbContext(DbContextOptions<SettingsDbContext> options) : DbContext(options)
{
    public const string Schema = "settings";

    public DbSet<Parameter> Parameters => Set<Parameter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Parameter>(entity =>
        {
            entity.ToTable("parameters");
            entity.HasKey(x => x.Key);

            entity.Property(x => x.Key).HasColumnName("key").HasMaxLength(Parameter.KeyMaxLength);
            entity.Property(x => x.Value).HasColumnName("value").HasPrecision(18, 4);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            entity.Property(x => x.UpdatedByUserId).HasColumnName("updated_by_user_id");

            // Default values come with the migration: the table is never empty.
            entity.HasData(ParameterKeys.All.Select(d => new { d.Key, Value = d.Default }));
        });
    }
}
