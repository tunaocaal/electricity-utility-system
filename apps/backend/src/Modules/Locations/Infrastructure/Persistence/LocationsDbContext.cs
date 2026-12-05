using Microsoft.EntityFrameworkCore;
using Kcetas.Locations.Domain;
using Kcetas.Locations.Infrastructure.Persistence.Seed;

namespace Kcetas.Locations.Infrastructure.Persistence;

public class LocationsDbContext(DbContextOptions<LocationsDbContext> options) : DbContext(options)
{
    // Modülün tabloları Postgres'te bu şemada durur; başka modüller kendi şemalarını kullanır.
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

            // Id = plaka kodu: değeri biz veririz, veritabanı otomatik üretmez.
            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(Province.NameMaxLength).IsRequired();

            // 81 il sabit veri: migration ile tabloya yazılır.
            entity.HasData(ProvinceSeed.All);
        });

        modelBuilder.Entity<District>(entity =>
        {
            entity.ToTable("districts");

            entity.HasKey(x => x.Id);

            // İlçeler de sabit veri: Id'yi biz veririz (bkz. DistrictSeed), veritabanı üretmez.
            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.ProvinceId).HasColumnName("province_id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(District.NameMaxLength).IsRequired();

            // Her ilçe bir ile bağlı. Navigation property olmadan ilişkiyi buradan kuruyoruz:
            // districts.province_id -> provinces.id (yabancı anahtar).
            entity.HasOne<Province>()
                .WithMany()
                .HasForeignKey(x => x.ProvinceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Aynı ilde aynı adlı iki ilçe olamaz.
            entity.HasIndex(x => new { x.ProvinceId, x.Name }).IsUnique();

            entity.HasData(DistrictSeed.All);
        });
    }
}
