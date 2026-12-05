namespace Kcetas.Billing.Domain;

// Faturalama parametreleri. Gereksinim 10.2'ye göre ileride parametre tablosuna taşınacak.
public static class BillingRules
{
    // Fatura tarihinden son ödeme tarihine kadar gün.
    public const int DueDays = 15;

    // Kesme uyarısından sonra kesme iş emri açılabilmesi için beklenen iş günü (gereksinim 5.3: "5 iş günü").
    public const int DisconnectionWaitBusinessDays = 5;

    // Kesme-bağlama bedeli (TL, KDV hariç). SİMÜLASYON değeri.
    public const decimal ReconnectionFee = 250m;

    // Hafta sonlarını atlayarak iş günü ekle. (Resmi tatiller şimdilik hesapta yok.)
    public static DateOnly AddBusinessDays(DateOnly start, int days)
    {
        var date = start;
        while (days > 0)
        {
            date = date.AddDays(1);
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) days--;
        }
        return date;
    }
}
