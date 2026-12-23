using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Tests.Infrastructure;

namespace OnlineSrs.Tests;

public class JwtTests
{
    private static IConfiguration Config(string? key) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = key }).Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short-key")]
    [InlineData("0123456789012345678901234567890")] // 31 characters
    public void Missing_or_short_key_stops_startup(string? key) =>
        Assert.Throws<InvalidOperationException>(() => JwtOptions.From(Config(key)));

    [Fact]
    public void A_32_character_key_is_accepted() =>
        Assert.Equal(32, JwtOptions.From(Config(new string('k', 32))).Key.Length);

    [Fact]
    public void Token_carries_user_id_role_and_expiry()
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(TestJwt.TokenFor("Registrar Officer", userId: 42));

        Assert.Equal("42", token.Claims.Single(c => c.Type == AppClaims.UserId).Value);
        Assert.Equal("Registrar Officer", token.Claims.Single(c => c.Type == AppClaims.Role).Value);
        Assert.Equal("OnlineSrs.Api", token.Issuer);
        Assert.True(token.ValidTo > DateTime.UtcNow.AddMinutes(50));
    }
}
