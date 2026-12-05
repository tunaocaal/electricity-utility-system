namespace Kcetas.Billing.Domain;

// Faturalama parametreleri. Gereksinim 10.2'ye göre ileride parametre tablosuna taşınacak.
public static class BillingRules
{
    // Fatura tarihinden son ödeme tarihine kadar gün.
    public const int DueDays = 15;
}
