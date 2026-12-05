using Kcetas.Subscriptions.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Infrastructure.Persistence;

public class SubscriptionsDbContext(DbContextOptions<SubscriptionsDbContext> options) : DbContext(options)
{
    public const string Schema = "subscriptions";

    public DbSet<ConsumptionPoint> ConsumptionPoints => Set<ConsumptionPoint>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();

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

        modelBuilder.Entity<Subscriber>(entity =>
        {
            entity.ToTable("subscribers", table =>
            {
                // Veritabanı da türle alanların uyumunu korusun (kod hatası olsa bile):
                // bireyselde TCKN dolu ve VKN boş, kurumsalda tersi.
                table.HasCheckConstraint(
                    "ck_subscribers_type_fields",
                    "(type = 'Individual' AND national_id IS NOT NULL AND first_name IS NOT NULL AND last_name IS NOT NULL AND tax_number IS NULL AND company_name IS NULL)" +
                    " OR (type = 'Corporate' AND tax_number IS NOT NULL AND company_name IS NOT NULL AND national_id IS NULL AND first_name IS NULL AND last_name IS NULL)");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(Subscriber.NameMaxLength);
            entity.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(Subscriber.NameMaxLength);
            entity.Property(x => x.NationalId).HasColumnName("national_id").HasMaxLength(11).IsFixedLength();
            entity.Property(x => x.CompanyName).HasColumnName("company_name").HasMaxLength(Subscriber.CompanyNameMaxLength);
            entity.Property(x => x.TaxNumber).HasColumnName("tax_number").HasMaxLength(10).IsFixedLength();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(Subscriber.PhoneMaxLength);
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(Subscriber.EmailMaxLength);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            // DisplayName hesaplanan bir değer, kolonu yok.
            entity.Ignore(x => x.DisplayName);

            // Aynı TCKN / VKN ile iki abone olamaz. NULL'lar birbirine eşit sayılmaz,
            // bu yüzden kurumsalların boş TCKN'leri çakışmaz.
            entity.HasIndex(x => x.NationalId).IsUnique();
            entity.HasIndex(x => x.TaxNumber).IsUnique();
        });
    }
}
