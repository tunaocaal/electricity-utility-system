namespace Kcetas.Subscriptions.Features;

// KVKK (requirements ABN-04, 7.2): show personal data masked to users without the
// right to see it. Masking is only for DISPLAY: the database holds the full value.
public static class PersonalDataMask
{
    // "10000000146" -> "10*******46"
    public static string? Id(string? value) => KeepEnds(value, 2, 2);

    // "0352 111 22 33" -> "**********33": only the last 2 digits are visible (the format is hidden too).
    public static string? Phone(string? value)
    {
        if (value is null) return null;
        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        return digits.Length <= 2 ? new string('*', digits.Length) : new string('*', digits.Length - 2) + digits[^2..];
    }

    // "ayse@example.com" -> "a***@example.com"
    public static string? Email(string? value)
    {
        if (value is null) return null;
        var at = value.IndexOf('@');
        return at <= 0 ? "***" : value[0] + "***" + value[at..];
    }

    // Free-text address: fully hidden.
    public static string? Text(string? value) => value is null ? null : "***";

    private static string? KeepEnds(string? value, int head, int tail)
    {
        if (value is null) return null;
        if (value.Length <= head + tail) return new string('*', value.Length);
        return value[..head] + new string('*', value.Length - head - tail) + value[^tail..];
    }
}
