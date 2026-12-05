using Kcetas.Meters.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Meters.Infrastructure.Persistence;

public class MetersDbContext(DbContextOptions<MetersDbContext> options) : DbContext(options)
{
    public const string Schema = "meters";

    public DbSet<Meter> Meters => Set<Meter>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Meter>(entity =>
        {
            entity.ToTable("meters");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.SerialNumber).HasColumnName("serial_number").HasMaxLength(Meter.SerialNumberMaxLength).IsRequired();
            entity.Property(x => x.Brand).HasColumnName("brand").HasMaxLength(Meter.BrandMaxLength);
            entity.Property(x => x.Model).HasColumnName("model").HasMaxLength(Meter.ModelMaxLength);
            entity.Property(x => x.ManufactureYear).HasColumnName("manufacture_year");
            entity.Property(x => x.Phase).HasColumnName("phase").HasConversion<string>().HasMaxLength(20);
            // decimal için hassasiyet: toplam 10 basamak, 4'ü virgülden sonra (örn. 120.0000).
            entity.Property(x => x.Multiplier).HasColumnName("multiplier").HasPrecision(10, 4);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            entity.Property(x => x.InstalledAt).HasColumnName("installed_at");
            entity.Property(x => x.SealNumber).HasColumnName("seal_number").HasMaxLength(Meter.SealNumberMaxLength);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            entity.HasIndex(x => x.SerialNumber).IsUnique();

            // Listeyi duruma göre filtreleyeceğiz (?status=InStock).
            entity.HasIndex(x => x.Status);

            // Bir tüketim noktasında aynı anda en fazla BİR takılı sayaç. Kısmi (filtered) unique index:
            // sadece consumption_point_id dolu satırlara bakar. Aynı anda gelen iki "tak" isteğinden
            // ikisi de kod kontrolünü geçse bile veritabanı ikincisini reddeder.
            entity.HasIndex(x => x.ConsumptionPointId)
                .IsUnique()
                .HasFilter("consumption_point_id IS NOT NULL");
        });

        modelBuilder.Entity<MeterReading>(entity =>
        {
            entity.ToTable("meter_readings", table =>
            {
                table.HasCheckConstraint("ck_meter_readings_value_not_negative", "value >= 0");
                // Ya endeks vardır ya da okunamama nedeni; ikisi birden / hiçbiri olmaz.
                table.HasCheckConstraint("ck_meter_readings_value_or_reason", "(value IS NULL) = (unreadable_reason IS NOT NULL)");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.MeterId).HasColumnName("meter_id");
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            // 8 tam + 3 ondalık hane (99.999.999,999 kWh'ye kadar).
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Source).HasColumnName("source").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Value).HasColumnName("value").HasPrecision(11, 3);
            entity.Property(x => x.UnreadableReason).HasColumnName("unreadable_reason").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.PreviousValue).HasColumnName("previous_value").HasPrecision(11, 3);
            // Tüketim = fark * çarpan; çarpan 10.000'e kadar olabildiği için daha geniş.
            entity.Property(x => x.Consumption).HasColumnName("consumption").HasPrecision(16, 3);
            entity.Property(x => x.IsAnomaly).HasColumnName("is_anomaly");
            entity.Property(x => x.AnomalyReason).HasColumnName("anomaly_reason").HasMaxLength(300);
            entity.Property(x => x.Note).HasColumnName("note").HasMaxLength(MeterReading.NoteMaxLength);
            entity.Property(x => x.WorkOrderId).HasColumnName("work_order_id");
            entity.Property(x => x.BilledInvoiceId).HasColumnName("billed_invoice_id");
            entity.Property(x => x.ClientId).HasColumnName("client_id");
            entity.Property(x => x.ReviewedByUserId).HasColumnName("reviewed_by_user_id");
            entity.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            entity.Property(x => x.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(300);
            entity.Property(x => x.ReadAt).HasColumnName("read_at");
            entity.Property(x => x.ReadByUserId).HasColumnName("read_by_user_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");

            // Aynı modül: okumalar sayaca gerçek yabancı anahtarla bağlı.
            entity.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Restrict);

            // "Bu sayacın son okuması" sorgusu (meter_id = ? ORDER BY read_at DESC LIMIT 1) bu index'le hızlı.
            // Unique: aynı sayaç aynı anda iki kez okunmuş olamaz.
            entity.HasIndex(x => new { x.MeterId, x.ReadAt }).IsUnique();

            // Faturalama "şu noktanın şu dönemdeki okumaları"nı soracak.
            entity.HasIndex(x => new { x.ConsumptionPointId, x.ReadAt });

            // Hesaplanan değer, kolonu yok.
            entity.Ignore(x => x.IsValidBase);

            entity.HasIndex(x => x.BilledInvoiceId).HasFilter("billed_invoice_id IS NOT NULL");

            // Saha cihazının verdiği Id benzersiz: senkronizasyon tekrarı yeni okuma açmasın.
            entity.HasIndex(x => x.ClientId).IsUnique().HasFilter("client_id IS NOT NULL");

            // "Bu iş emri zaten işlendi mi?" sorusu için.
            entity.HasIndex(x => x.WorkOrderId).HasFilter("work_order_id IS NOT NULL");

            // Bir sayaçta aynı anda en fazla bir "doğrulama bekliyor" okuma: o çözülmeden yenisi
            // alınmaz (yoksa yeni okumanın "önceki"si sonradan reddedilip geçersiz kalabilirdi).
            entity.HasIndex(x => x.MeterId)
                .IsUnique()
                .HasFilter("status = 'PendingReview'")
                .HasDatabaseName("ix_meter_readings_one_pending_per_meter");
        });
    }
}
