namespace Kcetas.Billing.Domain;

public enum InvoiceLineType
{
    Energy,          // enerji bedeli = kWh * enerji birim fiyatı
    Distribution,    // dağıtım bedeli = kWh * dağıtım birim fiyatı
    ConsumptionTax,  // elektrik tüketim vergisi = (enerji + dağıtım) * oran
    Vat,             // KDV = (enerji + dağıtım + tüketim vergisi + hizmet bedelleri) * oran
    ServiceCharge    // hizmet bedeli (örn. kesme-bağlama bedeli, SAH-06)
}

// Faturaya eklenecek tüketim dışı bedel.
public sealed record ExtraCharge(Guid Id, string Description, decimal Amount);

public sealed record CalculatedLine(InvoiceLineType Type, string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

public sealed record CalculatedInvoice(IReadOnlyList<CalculatedLine> Lines, decimal Subtotal, decimal TaxTotal, decimal Total);

// Fatura hesabı: saf fonksiyon. Veritabanı, saat, HTTP yok; aynı girdiye hep aynı sonuç.
// Bu yüzden kuruşu kuruşuna birim testle doğrulanabilir.
public static class InvoiceCalculator
{
    public static CalculatedInvoice Calculate(decimal consumptionKwh, TariffRate tariff, IReadOnlyList<ExtraCharge>? charges = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(consumptionKwh);
        charges ??= [];

        // Her kalem kuruşa yuvarlanır, toplam yuvarlanmış kalemlerin toplamıdır: faturadaki satırlar
        // elle toplandığında da aynı sonucu versin. Yarım kuruş yukarı (AwayFromZero), bankacı yuvarlaması değil.
        var energy = Round(consumptionKwh * tariff.EnergyUnitPrice);
        var distribution = Round(consumptionKwh * tariff.DistributionUnitPrice);
        var serviceTotal = charges.Sum(c => Round(c.Amount));

        // Tüketim vergisi sadece enerji + dağıtım üzerinden; KDV hizmet bedellerini de kapsar.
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
