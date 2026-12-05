using Kcetas.Subscriptions.Domain;

namespace Kcetas.Subscriptions.Tests.Domain;

public class TurkishIdsTests
{
    [Theory]
    [InlineData("10000000146")]   // kontrol haneleri tutan, sık kullanılan test TCKN'si
    public void Valid_national_ids_pass(string value)
    {
        Assert.True(TurkishIds.IsValidNationalId(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1000000014")]    // 10 hane
    [InlineData("100000001460")]  // 12 hane
    [InlineData("00000000146")]   // 0 ile başlıyor
    [InlineData("10000000145")]   // 11. hane yanlış
    [InlineData("10000000156")]   // 10. hane yanlış
    [InlineData("1000000014a")]   // harf
    public void Invalid_national_ids_fail(string? value)
    {
        Assert.False(TurkishIds.IsValidNationalId(value));
    }

    [Theory]
    [InlineData("1234567890")]
    public void Valid_tax_numbers_pass(string value)
    {
        Assert.True(TurkishIds.IsValidTaxNumber(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("123456789")]     // 9 hane
    [InlineData("1234567891")]    // kontrol hanesi yanlış
    [InlineData("12345678a0")]
    public void Invalid_tax_numbers_fail(string? value)
    {
        Assert.False(TurkishIds.IsValidTaxNumber(value));
    }
}
