using Kcetas.Complaints.Domain;

namespace Kcetas.Complaints.Tests.Domain;

public class ComplaintTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.NewGuid();

    private static Complaint New(ComplaintType type = ComplaintType.ConsumerComplaint, Guid? invoice = null, Guid? reading = null) =>
        Complaint.Create(type, ComplaintChannel.Phone, Guid.NewGuid(), null, invoice, reading, "  Fatura yüksek geldi.  ", 15, User, Now);

    [Fact]
    public void Starts_open_with_a_response_deadline()
    {
        var c = New();

        Assert.Equal(ComplaintStatus.Open, c.Status);
        Assert.Equal(new DateOnly(2026, 12, 20), c.DueDate);
        Assert.Equal("Fatura yüksek geldi.", c.Description);
        Assert.False(c.IsOverdue(new DateOnly(2026, 12, 20)));
        Assert.True(c.IsOverdue(new DateOnly(2026, 12, 21)));
    }

    [Fact]
    public void Objections_need_their_subject()
    {
        Assert.Throws<ArgumentException>(() => New(ComplaintType.InvoiceObjection));
        Assert.Throws<ArgumentException>(() => New(ComplaintType.ReadingObjection));
        Assert.NotNull(New(ComplaintType.InvoiceObjection, invoice: Guid.NewGuid()).InvoiceId);
    }

    [Fact]
    public void Unrelated_subject_ids_are_dropped()
    {
        var c = New(ComplaintType.ConsumerComplaint, invoice: Guid.NewGuid(), reading: Guid.NewGuid());
        Assert.Null(c.InvoiceId);
        Assert.Null(c.ReadingId);
    }

    [Fact]
    public void Closing_records_the_decision_once()
    {
        var c = New();
        c.StartReview(User);
        c.Close(accepted: false, "Okuma doğru, sayaç test edildi.", User, Now);

        Assert.Equal(ComplaintStatus.Rejected, c.Status);
        Assert.False(c.IsOverdue(new DateOnly(2027, 1, 1)));
        Assert.Throws<InvalidOperationException>(() => c.Close(true, "x", User, Now));
        Assert.Throws<InvalidOperationException>(() => c.StartReview(User));
    }

    [Fact]
    public void Closing_needs_a_resolution()
    {
        Assert.Throws<ArgumentException>(() => New().Close(true, " ", User, Now));
    }
}
