using Kcetas.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.Notifications.Infrastructure.Persistence;

public class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public const string Schema = "notifications";

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.SubscriberId).HasColumnName("subscriber_id");
            entity.Property(x => x.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Channel).HasColumnName("channel").HasConversion<string>().HasMaxLength(10);
            entity.Property(x => x.RelatedId).HasColumnName("related_id");
            entity.Property(x => x.MaskedRecipient).HasColumnName("masked_recipient").HasMaxLength(256);
            entity.Property(x => x.Message).HasColumnName("message").HasMaxLength(Notification.MessageMaxLength);
            entity.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(100);
            entity.Property(x => x.DeliveryResult).HasColumnName("delivery_result").HasMaxLength(100);
            entity.Property(x => x.SentAt).HasColumnName("sent_at");

            entity.HasIndex(x => x.IdempotencyKey).IsUnique();
            entity.HasIndex(x => new { x.SubscriberId, x.SentAt });
        });
    }
}
