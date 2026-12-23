using OnlineSrs.Api.Rules;

namespace OnlineSrs.Tests;

public class EmailNormalizerTests
{
    [Theory]
    [InlineData("Abebe@Mail.com", "abebe@mail.com")]
    [InlineData("  abebe@mail.com  ", "abebe@mail.com")]
    [InlineData("ABEBE@MAIL.COM\t", "abebe@mail.com")]
    public void Trims_and_lowercases(string input, string expected) =>
        Assert.Equal(expected, EmailNormalizer.Normalize(input));
}
