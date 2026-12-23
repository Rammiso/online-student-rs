using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Validators;

namespace OnlineSrs.Tests;

public class AccountValidatorTests
{
    private static readonly RegisterRequest Valid = new("Abebe Kebede", "abebe@mail.com", "ID-123", "12345678");

    [Fact]
    public void A_complete_request_is_valid() =>
        Assert.True(new RegisterRequestValidator().Validate(Valid).IsValid);

    [Fact]
    public void A_short_password_gives_a_clear_message()
    {
        var result = new RegisterRequestValidator().Validate(Valid with { Password = "1234567" });

        var error = Assert.Single(result.Errors);
        Assert.Equal("Password", error.PropertyName);
        Assert.Equal("Password must be at least 8 characters.", error.ErrorMessage);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    [InlineData(null)]
    public void A_bad_email_is_refused(string? email) =>
        Assert.False(new RegisterRequestValidator().Validate(Valid with { Email = email }).IsValid);

    [Fact]
    public void National_id_is_required_for_applicants() =>
        Assert.False(new RegisterRequestValidator().Validate(Valid with { NationalId = " " }).IsValid);

    [Fact]
    public void A_registrar_needs_no_national_id() =>
        Assert.True(new CreateRegistrarRequestValidator()
            .Validate(new CreateRegistrarRequest("Hana Tesfaye", "hana@srs.local", "12345678")).IsValid);
}
