using System.Text;

namespace OnlineSrs.Api.Rules;

/// <summary>Password rule of US-01: at least 8 characters. Checked before hashing.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    /// <summary>BCrypt only uses the first 72 bytes, so a longer password would be silently cut. It is refused instead.</summary>
    public const int MaxBytes = 72;

    /// <summary>Returns a message for the user, or null when the password is acceptable.</summary>
    public static string? Validate(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "Password is required.";
        }

        if (password.Length < MinLength)
        {
            return $"Password must be at least {MinLength} characters.";
        }

        if (Encoding.UTF8.GetByteCount(password) > MaxBytes)
        {
            return $"Password must be at most {MaxBytes} bytes long.";
        }

        return null;
    }

    public static bool IsValid(string? password) => Validate(password) is null;
}
