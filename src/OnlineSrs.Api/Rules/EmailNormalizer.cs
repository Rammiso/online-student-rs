namespace OnlineSrs.Api.Rules;

/// <summary>
/// One spelling for every email before it is stored or compared, so "Abebe@Mail.com " and
/// "abebe@mail.com" are the same account (BR-06).
/// </summary>
public static class EmailNormalizer
{
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
