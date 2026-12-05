using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Subscriptions.Infrastructure.Persistence;

public class SubscriptionsDbContext(DbContextOptions<SubscriptionsDbContext> options) : DbContext(options)
{
    public const string Schema = "subscriptions";

    public DbSet<ConsumptionPoint> ConsumptionPoints => Set<ConsumptionPoint>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    // Postgres sequence for contract numbers: the next number on every call, so two
    // contracts never get the same number even with concurrent requests.
    public const string SubscriptionNumberSequence = "subscription_number_seq";

    // Sequence used when no unique code comes from outside (1000000001, 1000000002...).
    public const string UniqueCodeSequence = "consumption_point_code_seq";

    public const string SubscriberNumberSequence = "subscriber_number_seq";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        // Trigram search (an index for ILIKE '%...%'): subscriber name / company name search.
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.HasSequence<long>(SubscriptionNumberSequence).StartsAt(100_001);
        modelBuilder.HasSequence<long>(UniqueCodeSequence).StartsAt(1_000_000_001);
        modelBuilder.HasSequence<long>(SubscriberNumberSequence).StartsAt(5_000_001);

        modelBuilder.Entity<ConsumptionPoint>(entity =>
        {
            entity.ToTable("consumption_points");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            // When no value is given (null) EF Core leaves the column out of the INSERT and the database default
            // (sequence) runs; when given, that value is written. Either way the value is read back into the
            // object after the INSERT.
            entity.Property(x => x.UniqueCode).HasColumnName("unique_code").HasMaxLength(ConsumptionPoint.UniqueCodeMaxLength)
                .HasDefaultValueSql($"nextval('{Schema}.{UniqueCodeSequence}')::text")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ConnectionApprovedAt).HasColumnName("connection_approved_at");
            entity.Property(x => x.DistrictId).HasColumnName("district_id");
            entity.Property(x => x.Neighborhood).HasColumnName("neighborhood").HasMaxLength(ConsumptionPoint.NeighborhoodMaxLength).IsRequired();
            entity.Property(x => x.BuildingNo).HasColumnName("building_no").HasMaxLength(ConsumptionPoint.BuildingNoMaxLength);
            entity.Property(x => x.UnitNo).HasColumnName("unit_no").HasMaxLength(ConsumptionPoint.UnitNoMaxLength);
            entity.Property(x => x.AddressLine).HasColumnName("address_line").HasMaxLength(ConsumptionPoint.AddressLineMaxLength).IsRequired();
            // 6 decimal places ≈ 10 cm precision.
            entity.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
            entity.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
            entity.Property(x => x.ConnectionPowerKw).HasColumnName("connection_power_kw").HasPrecision(10, 2);
            entity.Property(x => x.ConsumerGroup).HasColumnName("consumer_group").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            // The list is filtered by district (?districtId=3807).
            entity.HasIndex(x => x.DistrictId);

            // The unique code is unique system-wide (requirement 4.1.3).
            entity.HasIndex(x => x.UniqueCode).IsUnique();
        });

        modelBuilder.Entity<Subscriber>(entity =>
        {
            entity.ToTable("subscribers", table =>
            {
                // The database also guards that the fields match the type (even if the
                // code has a bug): national id set and tax number empty for
                // individuals, the opposite for corporates.
                table.HasCheckConstraint(
                    "ck_subscribers_type_fields",
                    "(type = 'Individual' AND national_id IS NOT NULL AND first_name IS NOT NULL AND last_name IS NOT NULL AND tax_number IS NULL AND company_name IS NULL)" +
                    " OR (type = 'Corporate' AND tax_number IS NOT NULL AND company_name IS NOT NULL AND national_id IS NULL AND first_name IS NULL AND last_name IS NULL)");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Number).HasColumnName("number")
                .HasDefaultValueSql($"nextval('{Schema}.{SubscriberNumberSequence}')")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(Subscriber.NameMaxLength);
            entity.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(Subscriber.NameMaxLength);
            entity.Property(x => x.NationalId).HasColumnName("national_id").HasMaxLength(11).IsFixedLength();
            entity.Property(x => x.CompanyName).HasColumnName("company_name").HasMaxLength(Subscriber.CompanyNameMaxLength);
            entity.Property(x => x.TaxNumber).HasColumnName("tax_number").HasMaxLength(10).IsFixedLength();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(Subscriber.PhoneMaxLength);
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(Subscriber.EmailMaxLength);
            entity.Property(x => x.MailingAddress).HasColumnName("mailing_address").HasMaxLength(Subscriber.MailingAddressMaxLength);
            entity.Property(x => x.SmsConsent).HasColumnName("sms_consent");
            entity.Property(x => x.EmailConsent).HasColumnName("email_consent");
            entity.Property(x => x.IsSynthetic).HasColumnName("is_synthetic");
            entity.Property(x => x.Protection).HasColumnName("protection").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ProtectionReason).HasColumnName("protection_reason").HasMaxLength(300);
            entity.Property(x => x.ProtectionChangedAt).HasColumnName("protection_changed_at");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            // DisplayName is a computed value, no column.
            entity.Ignore(x => x.DisplayName);

            // No two subscribers with the same national id / tax number. NULLs are
            // not equal to each other, so the empty national ids of corporates do not
            // clash.
            entity.HasIndex(x => x.NationalId).IsUnique();
            entity.HasIndex(x => x.TaxNumber).IsUnique();
            entity.HasIndex(x => x.Number).IsUnique();
        });

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.ToTable("subscriptions", table =>
            {
                table.HasCheckConstraint("ck_subscriptions_end_after_start", "end_date IS NULL OR end_date >= start_date");
                table.HasCheckConstraint("ck_subscriptions_deposit_not_negative", "security_deposit >= 0");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            // The database assigns the value; EF Core reads it back after the INSERT into the object.
            entity.Property(x => x.Number).HasColumnName("number")
                .HasDefaultValueSql($"nextval('{Schema}.{SubscriptionNumberSequence}')")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.SubscriberId).HasColumnName("subscriber_id");
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.StartDate).HasColumnName("start_date");
            entity.Property(x => x.EndDate).HasColumnName("end_date");
            entity.Property(x => x.SecurityDeposit).HasColumnName("security_deposit").HasPrecision(12, 2);
            entity.Property(x => x.DepositPaidAt).HasColumnName("deposit_paid_at");
            entity.Property(x => x.ActivatedAt).HasColumnName("activated_at");
            entity.Property(x => x.StartMeterId).HasColumnName("start_meter_id");
            entity.Property(x => x.StartReadingId).HasColumnName("start_reading_id");
            entity.Property(x => x.StartReadingValue).HasColumnName("start_reading_value").HasPrecision(11, 3);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            entity.Property(x => x.TerminatedAt).HasColumnName("terminated_at");
            entity.Property(x => x.SuspendedAt).HasColumnName("suspended_at");

            entity.HasIndex(x => x.Number).IsUnique();

            // Same module: real foreign keys. A subscriber/point with contracts cannot be deleted.
            entity.HasOne<Subscriber>().WithMany().HasForeignKey(x => x.SubscriberId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConsumptionPoint>().WithMany().HasForeignKey(x => x.ConsumptionPointId).OnDelete(DeleteBehavior.Restrict);

            // One OPEN contract per point at a time (ABN-01): waiting ones count too, otherwise two
            // "waiting for deposit" contracts could be opened at the same point and both try to
            // activate. Terminated ones are outside the filter: a point can have many contracts in its
            // history.
            entity.HasIndex(x => x.ConsumptionPointId)
                .IsUnique()
                .HasFilter("status <> 'Terminated'")
                .HasDatabaseName("ix_subscriptions_one_open_per_point");

            entity.Ignore(x => x.IsOpen);
        });
    }
}
