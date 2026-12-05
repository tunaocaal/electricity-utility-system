using Kcetas.Audit.Domain;

namespace Kcetas.Audit.Tests.Domain;

public class AuditMaskTests
{
    [Theory]
    [InlineData("PasswordHash")]
    [InlineData("TokenHash")]
    [InlineData("NationalId")]
    [InlineData("TaxNumber")]
    [InlineData("Phone")]
    [InlineData("Email")]
    [InlineData("MailingAddress")]
    public void Secrets_and_personal_data_are_masked(string property)
    {
        Assert.Equal(AuditMask.Masked, AuditMask.Apply(property, "gerçek değer"));
    }

    [Fact]
    public void Ordinary_fields_are_kept()
    {
        Assert.Equal("Active", AuditMask.Apply("Status", "Active"));
        Assert.Equal(150.5m, AuditMask.Apply("Value", 150.5m));
    }

    [Fact]
    public void A_null_personal_field_stays_null()
    {
        // "Never existed" and "existed but hidden" are different facts.
        Assert.Null(AuditMask.Apply("Phone", null));
    }

    [Fact]
    public void The_outbox_payload_is_not_logged()
    {
        Assert.True(AuditMask.IsSkipped("Payload"));
        Assert.False(AuditMask.IsSkipped("Status"));
    }
}
