using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Infrastructure.Security;

/// <summary>Claim names used in the token. The token handler is set not to rename them, so these are what the API reads.</summary>
public static class AppClaims
{
    public const string UserId = "sub";
    public const string Role = "role";
    public const string Name = "name";
    public const string Email = "email";
}

public sealed record IssuedToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    IssuedToken Create(UserAccount user, string roleName);
}

public sealed class JwtTokenService(JwtOptions options, TimeProvider clock) : ITokenService
{
    public IssuedToken Create(UserAccount user, string roleName)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(options.ExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims:
            [
                new Claim(AppClaims.UserId, user.UserId.ToString()),
                new Claim(AppClaims.Role, roleName),
                new Claim(AppClaims.Name, user.FullName),
                new Claim(AppClaims.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ],
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha256));

        return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
