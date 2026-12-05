using Kcetas.Billing.Domain;
using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Tests.Domain;

public class InvoiceCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    // Residential: energy 1.80, distribution 0.95 TRY/kWh, consumption tax 1%, VAT 20%.
    private static readonly TariffRate Residential =
        TariffRate.Create(ConsumerGroup.Residential, new DateOnly(2026, 1, 1), 1.80m, 0.95m, 0.01m, 0.20m, Guid.Empty, Now);

    [Fact]
    public void A_residential_bill_is_calculated_line_by_line()
    {
        // 150 kWh:
        //   energy      150 * 1.80            = 270.00
        //   distrib.    150 * 0.95            = 142.50
        //   cons. tax   412.50 * 0.01         =   4.125 -> 4.13 (half a cent rounds up)
        //   VAT         416.63 * 0.20         =  83.326 -> 83.33
        //   total                               499.96
        var bill = InvoiceCalculator.Calculate(150m, Residential);

        Assert.Equal([270.00m, 142.50m, 4.13m, 83.33m], bill.Lines.Select(l => l.Amount));
        Assert.Equal(412.50m, bill.Subtotal);
        Assert.Equal(87.46m, bill.TaxTotal);
        Assert.Equal(499.96m, bill.Total);
    }

    [Fact]
    public void The_total_is_the_sum_of_the_rounded_lines()
    {
        var bill = InvoiceCalculator.Calculate(123.456m, Residential);

        Assert.Equal(bill.Lines.Sum(l => l.Amount), bill.Total);
        Assert.All(bill.Lines, l => Assert.Equal(Math.Round(l.Amount, 2), l.Amount));
    }

    [Fact]
    public void Zero_consumption_gives_a_zero_bill()
    {
        Assert.Equal(0m, InvoiceCalculator.Calculate(0, Residential).Total);
    }

    [Fact]
    public void Negative_consumption_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.Calculate(-1, Residential));
    }
}

public class InvoiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly TariffRate Tariff =
        TariffRate.Create(ConsumerGroup.Residential, new DateOnly(2026, 1, 1), 1.80m, 0.95m, 0.01m, 0.20m, Guid.Empty, Now);
    private static readonly InvoiceSubject Subject = new(Guid.CreateVersion7(), 100001, Guid.CreateVersion7(), "Ayşe Yılmaz", Guid.CreateVersion7(), "1000000001");

    private static Invoice New() => Invoice.Create(
        Subject, Now.AddDays(-30), Now, 150m, [Guid.CreateVersion7(), Guid.CreateVersion7()], Tariff, [],
        new DateOnly(2026, 12, 5), 15, Guid.CreateVersion7(), Now);

    [Fact]
    public void A_new_invoice_is_calculated_with_four_lines_and_a_due_date()
    {
        var invoice = New();

        Assert.Equal(InvoiceStatus.Calculated, invoice.Status);
        Assert.Equal(4, invoice.Lines.Count);
        Assert.Equal(2, invoice.Readings.Count);
        Assert.Equal(new DateOnly(2026, 12, 20), invoice.DueDate);
        Assert.Equal(499.96m, invoice.Total);
    }

    [Fact]
    public void It_needs_readings_and_a_real_period()
    {
        Assert.Throws<ArgumentException>(() => Invoice.Create(Subject, Now, Now, 1, [Guid.CreateVersion7()], Tariff, [], new DateOnly(2026, 12, 5), 15, Guid.Empty, Now));
        Assert.Throws<ArgumentException>(() => Invoice.Create(Subject, Now.AddDays(-1), Now, 1, [], Tariff, [], new DateOnly(2026, 12, 5), 15, Guid.Empty, Now));
    }

    [Fact]
    public void Approve_then_cancel_reports_it_was_approved()
    {
        var invoice = New();

        invoice.Approve(Guid.CreateVersion7(), Now);
        var wasApproved = invoice.Cancel("Hatalı okuma", Now);

        Assert.True(wasApproved);
        Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);
        Assert.Throws<InvalidOperationException>(() => invoice.Cancel("tekrar", Now));
    }

    [Fact]
    public void A_cancelled_invoice_cannot_be_approved()
    {
        var invoice = New();
        invoice.Cancel("İtiraz", Now);

        Assert.Throws<InvalidOperationException>(() => invoice.Approve(Guid.CreateVersion7(), Now));
    }
}
