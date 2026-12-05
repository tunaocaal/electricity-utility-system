namespace Kcetas.Subscriptions.Domain;

// TC Kimlik No (TCKN) ve Vergi Kimlik No (VKN) kontrol haneleri.
// Rastgele yazılmış bir numarayı (12345678901 gibi) reddeder; numaranın gerçekten birine ait
// olduğunu GÖSTERMEZ (o, NVİ/GİB sorgusu ister).
public static class TurkishIds
{
    // 11 hane, ilk hane 0 değil;
    // 10. hane = ((1+3+5+7+9. haneler) * 7 - (2+4+6+8. haneler)) mod 10
    // 11. hane = (ilk 10 hanenin toplamı) mod 10
    public static bool IsValidNationalId(string? value)
    {
        if (value is not { Length: 11 } || !value.All(char.IsAsciiDigit) || value[0] == '0')
        {
            return false;
        }

        var d = value.Select(c => c - '0').ToArray();

        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];

        // C#'ta negatif sayının mod'u negatif çıkar (-3 % 10 = -3); +10 ile pozitife çekiyoruz.
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        var eleventh = d.Take(10).Sum() % 10;

        return d[9] == tenth && d[10] == eleventh;
    }

    // 10 hane; GİB'in kontrol hanesi algoritması.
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
