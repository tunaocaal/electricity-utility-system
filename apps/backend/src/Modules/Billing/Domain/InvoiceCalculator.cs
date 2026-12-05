namespace Kcetas.Billing.Domain;

public enum InvoiceLineType
{
    Energy,          // enerji bedeli = kWh * enerji birim fiyatı
    Distribution,    // dağıtım bedeli = kWh * dağıtım birim fiyatı
    ConsumptionTax,  // elektrik tüketim vergisi = (enerji + dağıtım) * oran
    Vat              // KDV = (enerji + dağıtım + tüketim vergisi) * oran
}

public sealed record CalculatedLine(InvoiceLineType Type, string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

public sealed record CalculatedInvoice(IReadOnlyList<CalculatedLine> Lines, decimal Subtotal, decimal TaxTotal, decimal Total);

// Fatura hesabı: saf fonksiyon. Veritabanı, saat, HTTP yok; aynı girdiye hep aynı sonuç.
// Bu yüzden kuruşu kuruşuna birim testle doğrulanabilir.
public static class InvoiceCalculator
{
    public static CalculatedInvoice Calculate(decimal consumptionKwh, TariffRate tariff)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(consumptionKwh);

        // Her kalem kuruşa yuvarlanır, toplam yuvarlanmış kalemlerin toplamıdır: faturadaki satırlar
        // elle toplandığında da aynı sonucu versin. Yarım kuruş yukarı (AwayFromZero), bankacı yuvarlaması değil.
        var energy = Round(consumptionKwh * tariff.EnergyUnitPrice);
        var distribution = Round(consumptionKwh * tariff.DistributionUnitPrice);
        var consumptionTax = Round((energy + distribution) * tariff.ConsumptionTaxRate);
        var vat = Round((energy + distribution + consumptionTax) * tariff.VatRate);

        var lines = new List<CalculatedLine>
        {
            new(InvoiceLineType.Energy, "Enerji bedeli", consumptionKwh, tariff.EnergyUnitPrice, energy),
            new(InvoiceLineType.Distribution, "Dağıtım bedeli", consumptionKwh, tariff.DistributionUnitPrice, distribution),
            new(InvoiceLineType.ConsumptionTax, "Elektrik tüketim vergisi", energy + distribution, tariff.ConsumptionTaxRate, consumptionTax),
            new(InvoiceLineType.Vat, "KDV", energy + distribution + consumptionTax, tariff.VatRate, vat)
        };

        var subtotal = energy + distribution;
        var taxTotal = consumptionTax + vat;

        return new CalculatedInvoice(lines, subtotal, taxTotal, subtotal + taxTotal);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
