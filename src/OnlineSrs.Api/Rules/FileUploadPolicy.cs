namespace OnlineSrs.Api.Rules;

/// <summary>
/// Rules for an uploaded document (US-06). The database allows the extensions pdf, jpg and png and a size of 1 to 5120 KB.
/// The content is checked as well, so a renamed program file is refused.
/// </summary>
public static class FileUploadPolicy
{
    public const int MaxSizeKb = 5120;
    public const long MaxSizeBytes = MaxSizeKb * 1024L;
    public const int HeaderLength = 8;

    /// <summary>
    /// The stored extension (pdf, jpg or png) for a file name, or null when the type is not allowed.
    /// Only the last extension counts, so "report.pdf.exe" is refused. ".jpeg" becomes "jpg" (the check constraint has no jpeg).
    /// </summary>
    public static string? NormalizeExtension(string? fileName)
    {
        var extension = Path.GetExtension(fileName ?? "").TrimStart('.').ToLowerInvariant();
        return extension switch
        {
            "pdf" => "pdf",
            "jpg" or "jpeg" => "jpg",
            "png" => "png",
            _ => null
        };
    }

    /// <summary>Size in whole kilobytes, rounded up, at least 1 for a non-empty file (the FileSizeKb column).</summary>
    public static int SizeKb(long bytes) => bytes <= 0 ? 0 : (int)Math.Max(1, (bytes + 1023) / 1024);

    public static bool IsSizeAllowed(long bytes) => bytes > 0 && SizeKb(bytes) <= MaxSizeKb;

    /// <summary>True when the first bytes of the file are the signature of the claimed type.</summary>
    public static bool MatchesContent(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        "pdf" => header.StartsWith("%PDF-"u8),
        "jpg" => header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
        "png" => header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        _ => false
    };

    /// <summary>The error code and message for a file that is refused, or null when the file is acceptable.</summary>
    public static (string Code, string Message)? Check(string? fileName, long length, ReadOnlySpan<byte> header)
    {
        var extension = NormalizeExtension(fileName);
        if (extension is null)
        {
            return ("FILE_TYPE_INVALID", "Only PDF, JPG and PNG files are accepted.");
        }

        if (length <= 0)
        {
            return ("FILE_EMPTY", "The file is empty.");
        }

        if (!IsSizeAllowed(length))
        {
            return ("FILE_TOO_LARGE", $"The file is larger than {MaxSizeKb / 1024} MB.");
        }

        if (!MatchesContent(extension, header))
        {
            return ("FILE_TYPE_INVALID", $"The content of the file is not a valid {extension.ToUpperInvariant()} file.");
        }

        return null;
    }
}
