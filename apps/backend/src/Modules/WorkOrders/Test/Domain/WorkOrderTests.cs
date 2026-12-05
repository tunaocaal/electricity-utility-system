using Kcetas.WorkOrders.Domain;

namespace Kcetas.WorkOrders.Tests.Domain;

public class WorkOrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Point = Guid.CreateVersion7();
    private static readonly Guid Creator = Guid.CreateVersion7();
    private static readonly Guid Tech = Guid.CreateVersion7();

    private static WorkOrder New(WorkOrderType type = WorkOrderType.MeterInstallation, WorkOrderReason? reason = null) =>
        WorkOrder.Create(type, Point, WorkOrderPriority.Normal, reason, null, null, Creator, Now);

    private static WorkOrder InProgress(WorkOrderType type = WorkOrderType.MeterInstallation, WorkOrderReason? reason = null)
    {
        var w = New(type, reason);
        w.Assign(Tech, Now);
        w.Start(Tech, Now);
        return w;
    }

    [Fact]
    public void A_new_work_order_is_open()
    {
        Assert.Equal(WorkOrderStatus.Open, New().Status);
    }

    [Fact]
    public void Replacement_and_removal_need_a_reason_installation_has_none()
    {
        Assert.Throws<ArgumentException>(() => New(WorkOrderType.MeterReplacement));
        Assert.Throws<ArgumentException>(() => New(WorkOrderType.MeterInstallation, WorkOrderReason.Fault));
        Assert.Equal(WorkOrderReason.Fault, New(WorkOrderType.MeterRemoval, WorkOrderReason.Fault).Reason);
    }

    [Fact]
    public void Only_the_assignee_can_start()
    {
        var w = New();
        w.Assign(Tech, Now);

        Assert.Throws<UnauthorizedAccessException>(() => w.Start(Guid.CreateVersion7(), Now));

        w.Start(Tech, Now);
        Assert.Equal(WorkOrderStatus.InProgress, w.Status);
    }

    [Fact]
    public void It_cannot_start_before_being_assigned()
    {
        Assert.Throws<InvalidOperationException>(() => New().Start(Tech, Now));
    }

    [Fact]
    public void Installation_result_needs_meter_seal_and_initial_reading()
    {
        var w = InProgress();

        var errors = w.ValidateResult(new WorkOrderResult());

        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.NewMeterId));
        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.SealNumber));
        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.InitialReading));
    }

    [Fact]
    public void Replacement_result_needs_both_readings_and_a_report_number()
    {
        var w = InProgress(WorkOrderType.MeterReplacement, WorkOrderReason.Fault);

        var errors = w.ValidateResult(new WorkOrderResult(Guid.CreateVersion7(), "M-1", 0));

        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.FinalReading));
        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.ReportNumber));
    }

    [Fact]
    public void A_removal_has_no_new_meter()
    {
        var w = InProgress(WorkOrderType.MeterRemoval, WorkOrderReason.Termination);

        var errors = w.ValidateResult(new WorkOrderResult(NewMeterId: Guid.CreateVersion7(), FinalReading: 10, ReportNumber: "T-1"));

        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.NewMeterId));
    }

    [Fact]
    public void Completing_keeps_the_result()
    {
        var w = InProgress();
        var meter = Guid.CreateVersion7();

        w.Complete(new WorkOrderResult(meter, " m-55 ", 0.5m), Tech, Now);

        Assert.Equal(WorkOrderStatus.Completed, w.Status);
        Assert.Equal(meter, w.NewMeterId);
        Assert.Equal("M-55", w.SealNumber);
        Assert.Equal(Now, w.FinishedAt);
        Assert.False(w.IsOpen);
    }

    [Fact]
    public void Failing_needs_a_reason_and_closes_it()
    {
        var w = InProgress();

        Assert.Throws<ArgumentException>(() => w.Fail(" ", Tech, Now));

        w.Fail("İç tesisat uygun değil", Tech, Now);
        Assert.Equal(WorkOrderStatus.Failed, w.Status);
    }

    [Fact]
    public void A_started_work_order_cannot_be_cancelled()
    {
        Assert.Throws<InvalidOperationException>(() => InProgress().Cancel("vazgeçildi", Now));
    }

    [Fact]
    public void An_assigned_work_order_can_be_reassigned_and_cancelled()
    {
        var w = New();
        w.Assign(Tech, Now);
        var other = Guid.CreateVersion7();

        w.Assign(other, Now);
        Assert.Equal(other, w.AssignedToUserId);

        w.Cancel("Abone randevuyu iptal etti", Now);
        Assert.Equal(WorkOrderStatus.Cancelled, w.Status);
    }

    [Fact]
    public void Disconnection_needs_the_subscription_and_no_reason()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkOrder.Create(WorkOrderType.Disconnection, Point, WorkOrderPriority.Normal, null, null, null, Creator, Now));
        Assert.Throws<ArgumentException>(() =>
            WorkOrder.Create(WorkOrderType.Disconnection, Point, WorkOrderPriority.Normal, WorkOrderReason.Other, "x", null, Creator, Now, Guid.CreateVersion7()));
    }

    [Fact]
    public void Disconnection_result_needs_a_reading_and_a_seal()
    {
        var w = WorkOrder.Create(WorkOrderType.Disconnection, Point, WorkOrderPriority.High, null, null, null, Creator, Now, Guid.CreateVersion7());
        w.Assign(Tech, Now);
        w.Start(Tech, Now);

        var errors = w.ValidateResult(new WorkOrderResult());

        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.FinalReading));
        Assert.Contains(errors, e => e.Field == nameof(WorkOrderResult.SealNumber));
        Assert.DoesNotContain(errors, e => e.Field == nameof(WorkOrderResult.NewMeterId));
    }

    [Fact]
    public void Reconnection_result_needs_only_a_seal()
    {
        var w = WorkOrder.Create(WorkOrderType.Reconnection, Point, WorkOrderPriority.Urgent, null, null, null, Creator, Now, Guid.CreateVersion7());
        w.Assign(Tech, Now);
        w.Start(Tech, Now);

        Assert.Equal([nameof(WorkOrderResult.SealNumber)], w.ValidateResult(new WorkOrderResult()).Select(e => e.Field));
    }

    [Fact]
    public void A_protected_disconnection_cannot_be_assigned_before_approval()
    {
        var w = WorkOrder.Create(WorkOrderType.Disconnection, Point, WorkOrderPriority.High, null, null, null, Creator, Now,
            Guid.CreateVersion7(), requiresApproval: true);

        Assert.Throws<InvalidOperationException>(() => w.Assign(Tech, Now));

        w.Approve(Creator, Now);
        w.Assign(Tech, Now);
        Assert.Equal(WorkOrderStatus.Assigned, w.Status);
        Assert.Throws<InvalidOperationException>(() => w.Approve(Creator, Now));
    }

    [Fact]
    public void A_final_reading_needs_the_subscription_and_the_reading()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkOrder.Create(WorkOrderType.FinalReading, Point, WorkOrderPriority.High, null, null, null, Creator, Now));

        var w = WorkOrder.Create(WorkOrderType.FinalReading, Point, WorkOrderPriority.High, null, null, null, Creator, Now, Guid.CreateVersion7());
        w.Assign(Tech, Now);
        w.Start(Tech, Now);

        Assert.Equal([nameof(WorkOrderResult.FinalReading)], w.ValidateResult(new WorkOrderResult()).Select(e => e.Field));
    }
}
