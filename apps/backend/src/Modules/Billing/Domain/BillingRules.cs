namespace Kcetas.Billing.Domain;

// Billing helpers. Due days, the disconnection waiting period and the reconnection fee live in the
// parameter table (Settings module, ISystemParameters).
public static class BillingRules
{
    // Add business days, skipping weekends. (Public holidays are not taken into account yet.)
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
