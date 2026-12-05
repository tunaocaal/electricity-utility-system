using Kcetas.Locations.Domain;

namespace Kcetas.Locations.Tests.Domain;

public class DistrictTests
{
    [Fact]
    public void Create_sets_all_fields()
    {
        var district = District.Create(3807, 38, " Kocasinan ");

        Assert.Equal(3807, district.Id);
        Assert.Equal(38, district.ProvinceId);
        Assert.Equal("Kocasinan", district.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_rejects_an_id_that_is_not_positive(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => District.Create(id, 38, "X"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(82)]
    public void Create_rejects_a_province_that_cannot_exist(int provinceId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => District.Create(3801, provinceId, "X"));
    }

    [Fact]
    public void Create_rejects_an_empty_name()
    {
        Assert.Throws<ArgumentException>(() => District.Create(3801, 38, " "));
    }
}
