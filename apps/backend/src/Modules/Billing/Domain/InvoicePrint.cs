using System.Globalization;
using System.Text;

namespace Kcetas.Billing.Domain;

public enum PrintFormat
{
    Thermal,   // the field device's thermal printer (plain text)
    Pdf        // PDF (mock: dosya yolu)
}

public enum DeliveryChannel
{
    HandedToSubscriber,  // aboneye elden
    LeftAtPremises,      // left at the address (door / mailbox)
    Email                // by email
}

// Field invoice print log (requirement 6.3): to whom, when, with which device and through which channel the
// document was delivered. A reason is required for the second and later prints of the same invoice.
public sealed class InvoicePrint
{
    public const int DeviceIdMaxLength = 50;
    public const int ReasonMaxLength = 200;

    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public int CopyNumber { get; private set; }
    public PrintFormat Format { get; private set; }
    public DeliveryChannel DeliveryChannel { get; private set; }
    public string DeviceId { get; private set; } = "";
    public string? Reason { get; private set; }

    // When it was printed on the device (it can be printed offline and synced later) and when it reached the server.
    public DateTimeOffset PrintedAt { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public Guid PrintedByUserId { get; private set; }

    private InvoicePrint() { }

    public static InvoicePrint Create(Invoice invoice, int previousCopies, PrintFormat format, DeliveryChannel channel,
        string deviceId, string? reason, DateTimeOffset printedAt, Guid userId, DateTimeOffset now)
    {
        if (invoice.Status != InvoiceStatus.Approved)
        {
            throw new InvalidOperationException("Only an approved invoice can be printed.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        deviceId = deviceId.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(deviceId.Length, DeviceIdMaxLength, nameof(deviceId));

        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        if (previousCopies > 0 && reason is null)
        {
            throw new ArgumentException("A reason is required to print the invoice again.", nameof(reason));
        }

        if (reason is { Length: > ReasonMaxLength }) throw new ArgumentOutOfRangeException(nameof(reason));
        if (printedAt > now.AddMinutes(5)) throw new ArgumentOutOfRangeException(nameof(printedAt), "Print time cannot be in the future.");

        return new InvoicePrint
        {
            Id = Guid.CreateVersion7(),
            InvoiceId = invoice.Id,
            CopyNumber = previousCopies + 1,
            Format = format,
            DeliveryChannel = channel,
            DeviceId = deviceId,
            Reason = reason,
            PrintedAt = printedAt,
            RecordedAt = now,
            PrintedByUserId = userId
        };
    }

    // 32-character plain text for the thermal printer. KVKK: NO national id / tax number or phone (6.3).
    public static string RenderThermal(Invoice i, int copyNumber)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        const int width = 32;
        var sb = new StringBuilder();

        void Line(string text = "") => sb.AppendLine(text.Length > width ? text[..width] : text);
        // Right-aligned value; if both parts do not fit, the value moves to the next line (no negative width for PadLeft).
        string Center(string text) => text.PadLeft((width + text.Length) / 2);

        void Pair(string left, string? right)
        {
            right ??= "-";
            if (left.Length + right.Length + 1 > width) { Line(left); Line(right.PadLeft(width)); }
            else Line(left + right.PadLeft(width - left.Length));
        }

        Line(new string('=', width));
        Line(Center("KCETAS (DEMO)"));
        Line(Center("ODEME BILDIRIMI"));
        Line(new string('=', width));
        Pair("Fatura No:", i.Number);
        Pair("Tekil Kod:", i.UniqueCode);
        Line(i.SubscriberName);
        Pair("Donem:", $"{i.PeriodStartAt.ToString("dd.MM.yy", tr)}-{i.PeriodEndAt.ToString("dd.MM.yy", tr)}");
        Pair("Tuketim:", i.ConsumptionKwh.ToString("0.###", tr) + " kWh");
        Line(new string('-', width));

        foreach (var line in i.Lines.OrderBy(l => l.Order))
        {
            Pair(Ascii(line.Description), line.Amount.ToString("N2", tr));
        }

        Line(new string('-', width));
        Pair("TOPLAM (TL):", i.Total.ToString("N2", tr));
        Pair("Son Odeme:", i.DueDate.ToString("dd.MM.yyyy", tr));
        if (copyNumber > 1) Line($"*** {copyNumber}. NUSHA ***");
        Line("Bilgi: Musteri Hizmetleri");
        Line(new string('=', width));

        return sb.ToString();
    }

    // Most thermal printers cannot print Turkish characters.
    private static string Ascii(string text) => text
        .Replace('ı', 'i').Replace('İ', 'I').Replace('ş', 's').Replace('Ş', 'S').Replace('ğ', 'g').Replace('Ğ', 'G')
        .Replace('ü', 'u').Replace('Ü', 'U').Replace('ö', 'o').Replace('Ö', 'O').Replace('ç', 'c').Replace('Ç', 'C');
}
