using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Infrastructure.Security;

namespace OnlineSrs.Tests.Infrastructure;

/// <summary>Makes real tokens signed with the test key, so the authorization rules run without a database.</summary>
public static class TestJwt
{
    public const string Key = "test-signing-key-test-signing-key-0123456789";

    public static JwtOptions Options => new() { Key = Key };

    public static string TokenFor(string roleName, int userId = 1)
    {
        var user = new UserAccount { UserId = userId, FullName = "Test User", Email = "test@example.com" };
        return new JwtTokenService(Options, TimeProvider.System).Create(user, roleName).Token;
    }
}
