namespace Kcetas.Subscriptions.Domain;

// Check digits of the national id (TCKN) and the tax number (VKN). Rejects a made-up number
// (such as 12345678901); it does NOT prove the number belongs to someone (that needs an
// NVİ/GİB query).
public static class TurkishIds
{
    // 11 digits, the first is not 0;
    // 10th digit = ((digits 1+3+5+7+9) * 7 - (digits 2+4+6+8)) mod 10
    // 11th digit = (sum of the first 10 digits) mod 10
    public static bool IsValidNationalId(string? value)
    {
        if (value is not { Length: 11 } || !value.All(char.IsAsciiDigit) || value[0] == '0')
        {
            return false;
        }

        var d = value.Select(c => c - '0').ToArray();

        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];

        // In C# the modulo of a negative number is negative (-3 % 10 = -3); adding 10 makes it positive.
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        var eleventh = d.Take(10).Sum() % 10;

        return d[9] == tenth && d[10] == eleventh;
    }

    // 10 digits; GİB's check digit algorithm.
    public static bool IsValidTaxNumber(string? value)
    {
        if (value is not { Length: 10 } || !value.All(char.IsAsciiDigit))
        {
            return false;
        }

        var d = value.Select(c => c - '0').ToArray();
        var sum = 0;

        for (var i = 0; i < 9; i++)
        {
            var tmp = (d[i] + 9 - i) % 10;
            var p = tmp * (1 << (9 - i)) % 9;

            if (tmp != 0 && p == 0)
            {
                p = 9;
            }

            sum += p;
        }

        return d[9] == (10 - sum % 10) % 10;
    }
}
