using Kcetas.Locations.Domain;

namespace Kcetas.Locations.Tests.Domain;

// Province.Create'in kuralları. Veritabanı yok: sadece C# nesnesi oluşturup bakıyoruz.
public class ProvinceTests
{
    [Fact]
    public void Create_sets_id_and_name()
    {
        var province = Province.Create(34, "İstanbul");

        Assert.Equal(34, province.Id);
        Assert.Equal("İstanbul", province.Name);
    }

    [Fact]
    public void Create_trims_the_name()
    {
        var province = Province.Create(34, "  İstanbul ");

        Assert.Equal("İstanbul", province.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(82)]
    public void Create_rejects_a_plate_code_outside_1_to_81(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Province.Create(id, "X"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(81)]
    public void Create_accepts_the_first_and_last_plate_code(int id)
    {
        var province = Province.Create(id, "X");

        Assert.Equal(id, province.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_an_empty_name(string name)
    {
        Assert.Throws<ArgumentException>(() => Province.Create(34, name));
    }

    [Fact]
    public void Create_rejects_a_null_name()
    {
        Assert.Throws<ArgumentNullException>(() => Province.Create(34, null!));
    }

    [Fact]
    public void Create_rejects_a_name_longer_than_the_limit()
    {
        var name = new string('a', Province.NameMaxLength + 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => Province.Create(34, name));
    }
}
