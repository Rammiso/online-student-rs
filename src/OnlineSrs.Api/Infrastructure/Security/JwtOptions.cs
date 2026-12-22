using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OnlineSrs.Api.Infrastructure.Security;

/// <summary>Token settings from the "Jwt" configuration section. The key comes from .env, user-secrets or the environment.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinKeyLength = 32;

    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "OnlineSrs.Api";
    public string Audience { get; set; } = "OnlineSrs.Client";
    public int ExpiryMinutes { get; set; } = 60;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));

    /// <summary>Reads and checks the settings. Throws at startup when the key is missing or too short.</summary>
    public static JwtOptions From(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<JwtOptions>() ?? new JwtOptions();

        if (string.IsNullOrWhiteSpace(options.Key) || options.Key.Length < MinKeyLength)
        {
            throw new InvalidOperationException(
                $"Setting 'Jwt:Key' is missing or shorter than {MinKeyLength} characters. " +
                "Set Jwt__Key in .env (generate one with: openssl rand -base64 48) or use dotnet user-secrets.");
        }

        if (options.ExpiryMinutes <= 0)
        {
            throw new InvalidOperationException("Setting 'Jwt:ExpiryMinutes' must be greater than 0.");
        }

        return options;
    }
}
