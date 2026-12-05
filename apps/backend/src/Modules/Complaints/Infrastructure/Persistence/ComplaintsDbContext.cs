using Kcetas.Complaints.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Complaints.Infrastructure.Persistence;

public class ComplaintsDbContext(DbContextOptions<ComplaintsDbContext> options) : DbContext(options)
{
    public const string Schema = "complaints";
    public const string NumberSequence = "complaint_number_seq";

    public DbSet<Complaint> Complaints => Set<Complaint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasSequence<long>(NumberSequence).StartsAt(900_001);

        modelBuilder.Entity<Complaint>(entity =>
        {
            entity.ToTable("complaints");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Number).HasColumnName("number")
                .HasDefaultValueSql($"nextval('{Schema}.{NumberSequence}')")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Channel).HasColumnName("channel").HasConversion<string>().HasMaxLength(10);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(10);
            entity.Property(x => x.SubscriberId).HasColumnName("subscriber_id");
            entity.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            entity.Property(x => x.InvoiceId).HasColumnName("invoice_id");
            entity.Property(x => x.ReadingId).HasColumnName("reading_id");
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(Complaint.DescriptionMaxLength);
            entity.Property(x => x.DueDate).HasColumnName("due_date");
            entity.Property(x => x.AssignedToUserId).HasColumnName("assigned_to_user_id");
            entity.Property(x => x.Resolution).HasColumnName("resolution").HasMaxLength(Complaint.ResolutionMaxLength);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            entity.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            entity.Property(x => x.ResolvedByUserId).HasColumnName("resolved_by_user_id");

            entity.HasIndex(x => x.Number).IsUnique();
            entity.HasIndex(x => x.SubscriberId);
            entity.HasIndex(x => new { x.Status, x.DueDate });

            // At most one open objection per invoice / reading at a time.
            entity.HasIndex(x => x.InvoiceId).IsUnique().HasFilter("invoice_id IS NOT NULL AND status IN ('Open', 'InReview')");
            entity.HasIndex(x => x.ReadingId).IsUnique().HasFilter("reading_id IS NOT NULL AND status IN ('Open', 'InReview')");
        });
    }
}
