using Microsoft.EntityFrameworkCore;
using Kcetas.Locations.Domain;
using Kcetas.Locations.Infrastructure.Persistence.Seed;

namespace Kcetas.Locations.Infrastructure.Persistence;

public class LocationsDbContext(DbContextOptions<LocationsDbContext> options) : DbContext(options)
{
    // The module's tables live in this Postgres schema; other modules use their own schemas.
    public const string Schema = "locations";

    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<District> Districts => Set<District>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Province>(entity =>
        {
            entity.ToTable("provinces");

            entity.HasKey(x => x.Id);

            // Id = plate code: we assign the value, the database does not generate it.
            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(Province.NameMaxLength).IsRequired();

            // The 81 provinces are fixed data: written to the table by a migration.
            entity.HasData(ProvinceSeed.All);
        });

        modelBuilder.Entity<District>(entity =>
        {
            entity.ToTable("districts");

            entity.HasKey(x => x.Id);

            // Districts are fixed data too: we assign the Id (see DistrictSeed), the database does not generate it.
            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.ProvinceId).HasColumnName("province_id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(District.NameMaxLength).IsRequired();

            // Every district belongs to a province. Without a navigation property the
            // relationship is configured here: districts.province_id -> provinces.id (foreign
            // key).
            entity.HasOne<Province>()
                .WithMany()
                .HasForeignKey(x => x.ProvinceId)
                .OnDelete(DeleteBehavior.Restrict);

            // No two districts with the same name in the same province.
            entity.HasIndex(x => new { x.ProvinceId, x.Name }).IsUnique();

            entity.HasData(DistrictSeed.All);
        });
    }
}
