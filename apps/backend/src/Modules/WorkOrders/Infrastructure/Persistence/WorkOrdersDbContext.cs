using Kcetas.WorkOrders.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kcetas.WorkOrders.Infrastructure.Persistence;

public class WorkOrdersDbContext(DbContextOptions<WorkOrdersDbContext> options) : DbContext(options)
{
    public const string Schema = "work_orders";
    public const string NumberSequence = "work_order_number_seq";

    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasSequence<long>(NumberSequence).StartsAt(700_001);

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.ToTable("work_orders");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(x => x.Number).HasColumnName("number")
                .HasDefaultValueSql($"nextval('{Schema}.{NumberSequence}')")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Priority).HasColumnName("priority").HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ConsumptionPointId).HasColumnName("consumption_point_id");
            entity.Property(x => x.SubscriptionId).HasColumnName("subscription_id");
            entity.Property(x => x.RequiresApproval).HasColumnName("requires_approval");
            entity.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            entity.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            entity.Property(x => x.Reason).HasColumnName("reason").HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(WorkOrder.DescriptionMaxLength);
            entity.Property(x => x.PlannedDate).HasColumnName("planned_date");
            entity.Property(x => x.AssignedToUserId).HasColumnName("assigned_to_user_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
            entity.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            entity.Property(x => x.AssignedAt).HasColumnName("assigned_at");
            entity.Property(x => x.StartedAt).HasColumnName("started_at");
            entity.Property(x => x.FinishedAt).HasColumnName("finished_at");
            entity.Property(x => x.NewMeterId).HasColumnName("new_meter_id");
            entity.Property(x => x.SealNumber).HasColumnName("seal_number").HasMaxLength(WorkOrder.SealNumberMaxLength);
            entity.Property(x => x.InitialReading).HasColumnName("initial_reading").HasPrecision(11, 3);
            entity.Property(x => x.FinalReading).HasColumnName("final_reading").HasPrecision(11, 3);
            entity.Property(x => x.ReportNumber).HasColumnName("report_number").HasMaxLength(WorkOrder.ReportNumberMaxLength);
            entity.Property(x => x.ResultNote).HasColumnName("result_note").HasMaxLength(WorkOrder.DescriptionMaxLength);
            entity.Property(x => x.FailureReason).HasColumnName("failure_reason").HasMaxLength(WorkOrder.ReasonTextMaxLength);

            entity.Ignore(x => x.IsOpen);

            entity.HasIndex(x => x.Number).IsUnique();

            // The staff member's "open jobs assigned to me" list.
            entity.HasIndex(x => new { x.AssignedToUserId, x.Status });

            // No two OPEN work orders of the same type at the same point (two teams must not go to replace the same meter).
            entity.HasIndex(x => new { x.ConsumptionPointId, x.Type })
                .IsUnique()
                .HasFilter("status IN ('Open', 'Assigned', 'InProgress')")
                .HasDatabaseName("ix_work_orders_one_open_per_point_and_type");
        });
    }
}
