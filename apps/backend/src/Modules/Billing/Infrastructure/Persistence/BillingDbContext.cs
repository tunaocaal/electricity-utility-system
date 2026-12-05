using Kcetas.Billing.Domain;
using Kcetas.Subscriptions.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Billing.Infrastructure.Persistence;

public class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public const string Schema = "billing";
    public const string InvoiceNumberSequence = "invoice_number_seq";

    public DbSet<TariffRate> TariffRates => Set<TariffRate>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<ServiceCharge> ServiceCharges => Set<ServiceCharge>();
    public DbSet<InvoicePrint> InvoicePrints => Set<InvoicePrint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasSequence<long>(InvoiceNumberSequence);

        modelBuilder.Entity<TariffRate>(entity =>
        {
            entity.ToTable("tariff_rates");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.ConsumerGroup).HasColumnName("consumer_group").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ValidFrom).HasColumnName("valid_from");
            entity.Property(x => x.EnergyUnitPrice).HasColumnName("energy_unit_price").HasPrecision(10, 4);
            entity.Property(x => x.DistributionUnitPrice).HasColumnName("distribution_unit_price").HasPrecision(10, 4);
            entity.Property(x => x.ConsumptionTaxRate).HasColumnName("consumption_tax_rate").HasPrecision(5, 4);
            entity.Property(x => x.VatRate).HasColumnName("vat_rate").HasPrecision(5, 4);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            // Bir grubun aynı tarihten geçerli iki fiyatı olamaz.
            entity.HasIndex(x => new { x.ConsumerGroup, x.ValidFrom }).IsUnique();

            entity.HasData(TariffSeed.All);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices", table =>
            {
                table.HasCheckConstraint("ck_invoices_period", "period_end_at > period_start_at");
                table.HasCheckConstraint("ck_invoices_total", "total = subtotal + tax_total");
            });
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Number).HasColumnName("number").HasMaxLength(20)
                .HasDefaultValueSql($"'KC' || to_char(current_date, 'YYYY') || lpad(nextval('{Schema}.{InvoiceNumberSequence}')::text, 7, '0')")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            entity.Property(x => x.SubscriptionNumber).HasColumnName("subscription_number");
            entity.Property(x => x.SubscriberId).HasColumnName("subscriber_id");
            entity.Property(x => x.SubscriberName).HasColumnName("subscriber_name").HasMaxLength(250);
            entity.Property(x => x.SubscriberIsCorporate).HasColumnName("subscriber_is_corporate");
            entity.Property(x => x.IntegrationStatus).HasColumnName("integration_status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.GibReference).HasColumnName("gib_reference").HasMaxLength(50);
            entity.Property(x => x.PaidAmount).HasColumnName("paid_amount").HasPrecision(14, 2);
            entity.Property(x => x.PaymentStatus).HasColumnName("payment_status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.LastPaymentAt).HasColumnName("last_payment_at");
            entity.Property(x => x.DisconnectionWarningSentAt).HasColumnName("disconnection_warning_sent_at");
            entity.Ignore(x => x.Remaining);
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            entity.Property(x => x.UniqueCode).HasColumnName("unique_code").HasMaxLength(20);
            entity.Property(x => x.PeriodStartAt).HasColumnName("period_start_at");
            entity.Property(x => x.PeriodEndAt).HasColumnName("period_end_at");
            entity.Property(x => x.ConsumptionKwh).HasColumnName("consumption_kwh").HasPrecision(16, 3);
            entity.Property(x => x.TariffRateId).HasColumnName("tariff_rate_id");
            entity.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(14, 2);
            entity.Property(x => x.TaxTotal).HasColumnName("tax_total").HasPrecision(14, 2);
            entity.Property(x => x.Total).HasColumnName("total").HasPrecision(14, 2);
            entity.Property(x => x.IssueDate).HasColumnName("issue_date");
            entity.Property(x => x.DueDate).HasColumnName("due_date");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            entity.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            entity.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            entity.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            entity.Property(x => x.CancellationReason).HasColumnName("cancellation_reason").HasMaxLength(Invoice.CancellationReasonMaxLength);

            entity.HasIndex(x => x.Number).IsUnique();
            entity.HasIndex(x => new { x.SubscriptionId, x.PeriodEndAt });

            // Bir sözleşmenin aynı anda tek "onay bekleyen" faturası olur: o onaylanmadan / iptal
            // edilmeden yenisi hesaplanmaz (iki fatura aynı okumaları toplamasın).
            entity.HasIndex(x => x.SubscriptionId)
                .IsUnique()
                .HasFilter("status = 'Calculated'")
                .HasDatabaseName("ix_invoices_one_calculated_per_subscription");

            // Tarife satırı silinemez (faturası olan fiyat geçmişte kalmalı).
            entity.HasOne<TariffRate>().WithMany().HasForeignKey(x => x.TariffRateId).OnDelete(DeleteBehavior.Restrict);

            // Kalemler ve okumalar faturanın parçası: fatura ile birlikte yüklenir/kaydedilir.
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Readings).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Readings).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasMany(x => x.Payments).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(x => x.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);

            // Gecikme taraması: onaylı + ödenmemiş + son ödeme tarihi.
            entity.HasIndex(x => new { x.Status, x.PaymentStatus, x.DueDate });
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("invoice_lines");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.InvoiceId).HasColumnName("invoice_id");
            entity.Property(x => x.Order).HasColumnName("line_order");
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(100);
            entity.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(16, 3);
            entity.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(10, 4);
            entity.Property(x => x.Amount).HasColumnName("amount").HasPrecision(14, 2);
        });

        modelBuilder.Entity<InvoiceReading>(entity =>
        {
            entity.ToTable("invoice_readings");
            entity.HasKey(x => new { x.InvoiceId, x.ReadingId });

            entity.Property(x => x.InvoiceId).HasColumnName("invoice_id");
            entity.Property(x => x.ReadingId).HasColumnName("reading_id");

            entity.HasIndex(x => x.ReadingId);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("integration_outbox");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.InvoiceId).HasColumnName("invoice_id");
            entity.Property(x => x.Target).HasColumnName("target").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(100);
            entity.Property(x => x.CorrelationId).HasColumnName("correlation_id");
            entity.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb");
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.AttemptCount).HasColumnName("attempt_count");
            entity.Property(x => x.NextAttemptAt).HasColumnName("next_attempt_at");
            entity.Property(x => x.LastAttemptAt).HasColumnName("last_attempt_at");
            entity.Property(x => x.LastErrorCode).HasColumnName("last_error_code").HasMaxLength(50);
            entity.Property(x => x.LastErrorMessage).HasColumnName("last_error_message").HasMaxLength(500);
            entity.Property(x => x.ExternalReference).HasColumnName("external_reference").HasMaxLength(50);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.SentAt).HasColumnName("sent_at");

            entity.Ignore(x => x.IsGib);

            // ENT-01: aynı fatura aynı hedefe aynı olay için bir kez.
            entity.HasIndex(x => x.IdempotencyKey).IsUnique();

            // İşçinin sorgusu: "zamanı gelmiş bekleyenler".
            entity.HasIndex(x => new { x.Status, x.NextAttemptAt });
            entity.HasIndex(x => x.InvoiceId);

            entity.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("payments", t => t.HasCheckConstraint("ck_payments_amount_positive", "amount > 0"));
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.InvoiceId).HasColumnName("invoice_id");
            entity.Property(x => x.Amount).HasColumnName("amount").HasPrecision(14, 2);
            entity.Property(x => x.Channel).HasColumnName("channel").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Reference).HasColumnName("reference").HasMaxLength(Payment.ReferenceMaxLength);
            entity.Property(x => x.PaidAt).HasColumnName("paid_at");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");

            // Aynı banka işlemi iki kez kaydedilmesin (tahsilat dosyası iki kez yüklense de).
            entity.HasIndex(x => new { x.Channel, x.Reference }).IsUnique();
        });

        modelBuilder.Entity<ServiceCharge>(entity =>
        {
            entity.ToTable("service_charges");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(100);
            entity.Property(x => x.Amount).HasColumnName("amount").HasPrecision(14, 2);
            entity.Property(x => x.SourceWorkOrderId).HasColumnName("source_work_order_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.BilledInvoiceId).HasColumnName("billed_invoice_id");

            entity.HasIndex(x => x.SourceWorkOrderId).IsUnique();
            entity.HasIndex(x => new { x.SubscriptionId, x.BilledInvoiceId });
        });

        modelBuilder.Entity<InvoicePrint>(entity =>
        {
            entity.ToTable("invoice_prints");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.InvoiceId).HasColumnName("invoice_id");
            entity.Property(x => x.CopyNumber).HasColumnName("copy_number");
            entity.Property(x => x.Format).HasColumnName("format").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.DeliveryChannel).HasColumnName("delivery_channel").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.DeviceId).HasColumnName("device_id").HasMaxLength(InvoicePrint.DeviceIdMaxLength);
            entity.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(InvoicePrint.ReasonMaxLength);
            entity.Property(x => x.PrintedAt).HasColumnName("printed_at");
            entity.Property(x => x.RecordedAt).HasColumnName("recorded_at");
            entity.Property(x => x.PrintedByUserId).HasColumnName("printed_by_user_id");

            // Aynı faturanın aynı nüsha numarası iki kez olmasın (aynı anda iki çıktı).
            entity.HasIndex(x => new { x.InvoiceId, x.CopyNumber }).IsUnique();

            entity.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
