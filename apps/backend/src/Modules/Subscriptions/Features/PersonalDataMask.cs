namespace Kcetas.Subscriptions.Features;

// KVKK (gereksinim ABN-04, 7.2): kişisel veriyi görme yetkisi olmayana maskeli göster.
// Maskeleme sadece GÖSTERİMDE: veritabanında tam değer durur.
public static class PersonalDataMask
{
    // "10000000146" -> "10*******46"
    public static string? Id(string? value) => KeepEnds(value, 2, 2);

    // "0352 111 22 33" -> "**********33": sadece son 2 rakam görünsün (yazım biçimi de gizlenir).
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

    // Serbest metin adres: tamamen gizli.
    public static string? Text(string? value) => value is null ? null : "***";

    private static string? KeepEnds(string? value, int head, int tail)
    {
        if (value is null) return null;
        if (value.Length <= head + tail) return new string('*', value.Length);
        return value[..head] + new string('*', value.Length - head - tail) + value[^tail..];
    }
}
