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
            // Decimal precision: 10 digits in total, 4 after the decimal point (e.g. 120.0000).
            entity.Property(x => x.Multiplier).HasColumnName("multiplier").HasPrecision(10, 4);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            entity.Property(x => x.InstalledAt).HasColumnName("installed_at");
            entity.Property(x => x.SealNumber).HasColumnName("seal_number").HasMaxLength(Meter.SealNumberMaxLength);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            entity.HasIndex(x => x.SerialNumber).IsUnique();

            // The list is filtered by status (?status=InStock).
            entity.HasIndex(x => x.Status);

            // At most ONE installed meter per consumption point at a time. Partial (filtered) unique
            // index: only looks at rows with consumption_point_id set. Even if two simultaneous
            // "install" requests both pass the code check, the database rejects the second.
            entity.HasIndex(x => x.ConsumptionPointId)
                .IsUnique()
                .HasFilter("consumption_point_id IS NOT NULL");
        });

        modelBuilder.Entity<MeterReading>(entity =>
        {
            entity.ToTable("meter_readings", table =>
            {
                table.HasCheckConstraint("ck_meter_readings_value_not_negative", "value >= 0");
                // Either an index or an unreadable reason; never both / neither.
                table.HasCheckConstraint("ck_meter_readings_value_or_reason", "(value IS NULL) = (unreadable_reason IS NOT NULL)");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.MeterId).HasColumnName("meter_id");
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            // 8 integer + 3 decimal digits (up to 99,999,999.999 kWh).
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Source).HasColumnName("source").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Value).HasColumnName("value").HasPrecision(11, 3);
            entity.Property(x => x.UnreadableReason).HasColumnName("unreadable_reason").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.PreviousValue).HasColumnName("previous_value").HasPrecision(11, 3);
            // Consumption = difference * multiplier; wider because the multiplier can be up to 10,000.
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

            // Same module: readings are linked to the meter with a real foreign key.
            entity.HasOne<Meter>().WithMany().HasForeignKey(x => x.MeterId).OnDelete(DeleteBehavior.Restrict);

            // The "latest reading of this meter" query (meter_id = ? ORDER BY read_at DESC LIMIT 1) is fast
            // with this index. Unique: the same meter cannot be read twice at the same moment.
            entity.HasIndex(x => new { x.MeterId, x.ReadAt }).IsUnique();

            // Billing will ask for "the readings of this point in this period".
            entity.HasIndex(x => new { x.ConsumptionPointId, x.ReadAt });

            // Period report (GET /reports/readings): without it a one-month report reads the whole table.
            entity.HasIndex(x => x.ReadAt);

            // Computed value, no column.
            entity.Ignore(x => x.IsValidBase);

            entity.HasIndex(x => x.BilledInvoiceId).HasFilter("billed_invoice_id IS NOT NULL");

            // The Id given by the field device is unique: a sync retry must not create a new reading.
            entity.HasIndex(x => x.ClientId).IsUnique().HasFilter("client_id IS NOT NULL");

            // For the question "was this work order already applied?".
            entity.HasIndex(x => x.WorkOrderId).HasFilter("work_order_id IS NOT NULL");

            // At most one "pending review" reading per meter at a time: no new reading until it
            // is resolved (otherwise the new reading's "previous" could be rejected later and
            // become invalid).
            entity.HasIndex(x => x.MeterId)
                .IsUnique()
                .HasFilter("status = 'PendingReview'")
                .HasDatabaseName("ix_meter_readings_one_pending_per_meter");
        });
    }
}
