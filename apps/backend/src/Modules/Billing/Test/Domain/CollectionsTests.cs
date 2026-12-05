using Kcetas.Billing.Domain;
using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Tests.Domain;

public class CollectionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly TariffRate Tariff =
        TariffRate.Create(ConsumerGroup.Residential, new DateOnly(2026, 1, 1), 1.80m, 0.95m, 0.01m, 0.20m, Guid.Empty, Now);
    private static readonly InvoiceSubject Subject = new(Guid.CreateVersion7(), 100001, Guid.CreateVersion7(), "X", Guid.CreateVersion7(), "1");

    private static Invoice Approved(IReadOnlyList<ExtraCharge>? charges = null)
    {
        var i = Invoice.Create(Subject, Now.AddDays(-30), Now, 150m, [Guid.CreateVersion7()], Tariff, charges ?? [], new DateOnly(2026, 12, 5), 15, Guid.Empty, Now);
        i.Approve(Guid.CreateVersion7(), Now);
        return i;
    }

    [Fact]
    public void Partial_then_full_payment()
    {
        var i = Approved();   // 499.96

        i.RecordPayment(200m, PaymentChannel.Online, "TX-1", Now, null, Now);
        Assert.Equal(PaymentStatus.PartiallyPaid, i.PaymentStatus);
        Assert.Equal(299.96m, i.Remaining);

        i.RecordPayment(299.96m, PaymentChannel.Bank, "TX-2", Now, null, Now);
        Assert.Equal(PaymentStatus.Paid, i.PaymentStatus);
        Assert.Equal(0m, i.Remaining);
    }

    [Fact]
    public void Overpayment_and_paying_an_unapproved_invoice_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Approved().RecordPayment(500m, PaymentChannel.Cash, "TX", Now, null, Now));

        var calculated = Invoice.Create(Subject, Now.AddDays(-30), Now, 150m, [Guid.CreateVersion7()], Tariff, [], new DateOnly(2026, 12, 5), 15, Guid.Empty, Now);
        Assert.Throws<InvalidOperationException>(() => calculated.RecordPayment(1m, PaymentChannel.Cash, "TX", Now, null, Now));
    }

    [Fact]
    public void A_paid_invoice_cannot_be_cancelled()
    {
        var i = Approved();
        i.RecordPayment(10m, PaymentChannel.Cash, "TX", Now, null, Now);

        Assert.Throws<InvalidOperationException>(() => i.Cancel("x", Now));
    }

    [Fact]
    public void Overdue_means_approved_unpaid_and_past_the_due_date()
    {
        var i = Approved();   // vade 2026-12-20

        Assert.False(i.IsOverdue(new DateOnly(2026, 12, 20)));
        Assert.True(i.IsOverdue(new DateOnly(2026, 12, 21)));

        i.RecordPayment(i.Remaining, PaymentChannel.Bank, "TX", Now, null, Now);
        Assert.False(i.IsOverdue(new DateOnly(2026, 12, 21)));
    }

    [Theory]
    [InlineData("2026-12-07", "2026-12-14")]   // Monday + 5 business days = Monday
    [InlineData("2026-12-11", "2026-12-18")]   // Friday + 5 = next Friday
    [InlineData("2026-12-12", "2026-12-18")]   // Saturday + 5 = Friday
    public void Business_days_skip_weekends(string start, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected), BillingRules.AddBusinessDays(DateOnly.Parse(start), 5));
    }

    [Fact]
    public void A_reconnection_fee_is_its_own_line_and_carries_vat_but_not_consumption_tax()
    {
        var bill = InvoiceCalculator.Calculate(150m, Tariff, [new ExtraCharge(Guid.NewGuid(), "Kesme-bağlama bedeli", 250m)]);

        // energy 270 + distribution 142.50 + charge 250; consumption tax only on 412.50 = 4.13; VAT (412.50+4.13+250)*0.2 = 133.326 -> 133.33
        Assert.Contains(bill.Lines, l => l.Type == InvoiceLineType.ServiceCharge && l.Amount == 250m);
        Assert.Equal(4.13m, bill.Lines.Single(l => l.Type == InvoiceLineType.ConsumptionTax).Amount);
        Assert.Equal(133.33m, bill.Lines.Single(l => l.Type == InvoiceLineType.Vat).Amount);
        Assert.Equal(799.96m, bill.Total);
    }
}
