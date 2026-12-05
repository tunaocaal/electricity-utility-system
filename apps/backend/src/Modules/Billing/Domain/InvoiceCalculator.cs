namespace Kcetas.Billing.Domain;

public enum InvoiceLineType
{
    Energy,          // energy charge = kWh * energy unit price
    Distribution,    // distribution charge = kWh * distribution unit price
    ConsumptionTax,  // electricity consumption tax = (energy + distribution) * rate
    Vat,             // VAT = (energy + distribution + consumption tax + service charges) * rate
    ServiceCharge    // service charge (e.g. disconnection-reconnection fee, SAH-06)
}

// A non-consumption charge to add to the invoice.
public sealed record ExtraCharge(Guid Id, string Description, decimal Amount);

public sealed record CalculatedLine(InvoiceLineType Type, string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

public sealed record CalculatedInvoice(IReadOnlyList<CalculatedLine> Lines, decimal Subtotal, decimal TaxTotal, decimal Total);

// Invoice calculation: a pure function. No database, clock or HTTP; the same input
// always gives the same result. That is why it can be verified to the cent with unit
// tests.
public static class InvoiceCalculator
{
    public static CalculatedInvoice Calculate(decimal consumptionKwh, TariffRate tariff, IReadOnlyList<ExtraCharge>? charges = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(consumptionKwh);
        charges ??= [];

        // Each line is rounded to the cent and the total is the sum of the rounded lines: adding up the invoice
        // lines by hand gives the same result. Half a cent rounds up (AwayFromZero), not banker's rounding.
        var energy = Round(consumptionKwh * tariff.EnergyUnitPrice);
        var distribution = Round(consumptionKwh * tariff.DistributionUnitPrice);
        var serviceTotal = charges.Sum(c => Round(c.Amount));

        // Consumption tax only on energy + distribution; VAT also covers service charges.
        var consumptionTax = Round((energy + distribution) * tariff.ConsumptionTaxRate);
        var vat = Round((energy + distribution + consumptionTax + serviceTotal) * tariff.VatRate);

        var lines = new List<CalculatedLine>
        {
            new(InvoiceLineType.Energy, "Enerji bedeli", consumptionKwh, tariff.EnergyUnitPrice, energy),
            new(InvoiceLineType.Distribution, "Dağıtım bedeli", consumptionKwh, tariff.DistributionUnitPrice, distribution)
        };

        lines.AddRange(charges.Select(c => new CalculatedLine(InvoiceLineType.ServiceCharge, c.Description, 1, Round(c.Amount), Round(c.Amount))));

        lines.Add(new(InvoiceLineType.ConsumptionTax, "Elektrik tüketim vergisi", energy + distribution, tariff.ConsumptionTaxRate, consumptionTax));
        lines.Add(new(InvoiceLineType.Vat, "KDV", energy + distribution + consumptionTax + serviceTotal, tariff.VatRate, vat));

        var subtotal = energy + distribution + serviceTotal;
        var taxTotal = consumptionTax + vat;

        return new CalculatedInvoice(lines, subtotal, taxTotal, subtotal + taxTotal);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
