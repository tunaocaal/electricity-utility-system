using Kcetas.Subscriptions.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Infrastructure.Persistence;

public class SubscriptionsDbContext(DbContextOptions<SubscriptionsDbContext> options) : DbContext(options)
{
    public const string Schema = "subscriptions";

    public DbSet<ConsumptionPoint> ConsumptionPoints => Set<ConsumptionPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<ConsumptionPoint>(entity =>
        {
            entity.ToTable("consumption_points");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.DistrictId).HasColumnName("district_id");
            entity.Property(x => x.Neighborhood).HasColumnName("neighborhood").HasMaxLength(ConsumptionPoint.NeighborhoodMaxLength).IsRequired();
            entity.Property(x => x.BuildingNo).HasColumnName("building_no").HasMaxLength(ConsumptionPoint.BuildingNoMaxLength);
            entity.Property(x => x.UnitNo).HasColumnName("unit_no").HasMaxLength(ConsumptionPoint.UnitNoMaxLength);
            entity.Property(x => x.AddressLine).HasColumnName("address_line").HasMaxLength(ConsumptionPoint.AddressLineMaxLength).IsRequired();
            entity.Property(x => x.ConnectionPowerKw).HasColumnName("connection_power_kw").HasPrecision(10, 2);
            entity.Property(x => x.ConsumerGroup).HasColumnName("consumer_group").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            // Liste ilçeye göre filtrelenir (?districtId=3807).
            entity.HasIndex(x => x.DistrictId);
        });
    }
}
