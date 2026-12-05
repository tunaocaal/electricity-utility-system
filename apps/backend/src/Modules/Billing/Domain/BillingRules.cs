namespace Kcetas.Billing.Domain;

// Faturalama yardımcıları. Vade günü, kesme bekleme süresi ve kesme-bağlama bedeli artık parametre
// tablosunda (Settings modülü, ISystemParameters).
public static class BillingRules
{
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
