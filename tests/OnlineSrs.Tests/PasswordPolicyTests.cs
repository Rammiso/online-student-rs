using OnlineSrs.Api.Rules;

namespace OnlineSrs.Tests;

public class PasswordPolicyTests
{
    [Fact]
    public void Seven_characters_fail()
    {
        Assert.False(PasswordPolicy.IsValid("1234567"));
        Assert.Equal("Password must be at least 8 characters.", PasswordPolicy.Validate("1234567"));
    }

    [Fact]
    public void Eight_characters_pass()
    {
        Assert.True(PasswordPolicy.IsValid("12345678"));
        Assert.Null(PasswordPolicy.Validate("12345678"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_password_fails(string? password) => Assert.False(PasswordPolicy.IsValid(password));

    [Fact]
    public void Seventy_two_bytes_pass_and_seventy_three_fail()
    {
        Assert.True(PasswordPolicy.IsValid(new string('a', 72)));
        Assert.False(PasswordPolicy.IsValid(new string('a', 73)));
    }

    [Fact]
    public void Length_limit_counts_bytes_not_characters()
    {
        // 37 two-byte characters are 74 bytes.
        Assert.False(PasswordPolicy.IsValid(new string('é', 37)));
    }
}
