using Kcetas.Billing.Domain;
using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Billing.Tests.Domain;

public class InvoicePrintTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly TariffRate Tariff =
        TariffRate.Create(ConsumerGroup.Residential, new DateOnly(2026, 1, 1), 1.80m, 0.95m, 0.01m, 0.20m, Guid.Empty, Now);

    private static Invoice Approved()
    {
        var subject = new InvoiceSubject(Guid.CreateVersion7(), 100001, Guid.CreateVersion7(), "Ayşe Yılmaz", Guid.CreateVersion7(), "1000000001");
        var i = Invoice.Create(subject, Now.AddDays(-30), Now, 150m, [Guid.CreateVersion7()], Tariff, [], new DateOnly(2026, 12, 5), 15, Guid.Empty, Now);
        i.Approve(Guid.CreateVersion7(), Now);
        return i;
    }

    [Fact]
    public void A_reprint_needs_a_reason()
    {
        var i = Approved();

        Assert.Equal(1, InvoicePrint.Create(i, 0, PrintFormat.Thermal, DeliveryChannel.HandedToSubscriber, "T-1", null, Now, Guid.Empty, Now).CopyNumber);
        Assert.Throws<ArgumentException>(() => InvoicePrint.Create(i, 1, PrintFormat.Thermal, DeliveryChannel.HandedToSubscriber, "T-1", null, Now, Guid.Empty, Now));
        Assert.Equal(2, InvoicePrint.Create(i, 1, PrintFormat.Thermal, DeliveryChannel.HandedToSubscriber, "T-1", "Abone kaybetti", Now, Guid.Empty, Now).CopyNumber);
    }

    [Fact]
    public void The_thermal_slip_fits_32_columns_and_has_no_personal_ids()
    {
        var slip = InvoicePrint.RenderThermal(Approved(), 2);

        Assert.All(slip.Split('\n', StringSplitOptions.RemoveEmptyEntries), l => Assert.True(l.TrimEnd('\r').Length <= 32, l));
        Assert.Contains("499,96", slip);          // Turkish format
        Assert.Contains("2. NUSHA", slip);
        Assert.DoesNotContain("TCKN", slip);
    }
}
