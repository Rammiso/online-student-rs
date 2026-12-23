using System.Text;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Tests;

public class FileUploadPolicyTests
{
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\n");
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Exe = Encoding.ASCII.GetBytes("MZ\x90\0\x03\0\0\0");

    [Theory]
    [InlineData("certificate.pdf", "pdf")]
    [InlineData("CERTIFICATE.PDF", "pdf")]
    [InlineData("photo.jpg", "jpg")]
    [InlineData("photo.JPEG", "jpg")]   // jpeg is stored as jpg
    [InlineData("scan.png", "png")]
    [InlineData("a.b.c.pdf", "pdf")]
    public void Allowed_extensions_are_mapped(string name, string expected) =>
        Assert.Equal(expected, FileUploadPolicy.NormalizeExtension(name));

    [Theory]
    [InlineData("setup.exe")]
    [InlineData("report.pdf.exe")]  // only the last extension counts
    [InlineData("noextension")]
    [InlineData("archive.zip")]
    [InlineData("doc.docx")]
    [InlineData("")]
    [InlineData(null)]
    public void Other_extensions_are_refused(string? name) => Assert.Null(FileUploadPolicy.NormalizeExtension(name));

    [Fact]
    public void A_double_extension_with_an_allowed_last_part_is_accepted_by_name_and_left_to_the_content_check() =>
        Assert.Equal("pdf", FileUploadPolicy.NormalizeExtension("report.exe.pdf"));

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    [InlineData(5_242_880, true)]   // exactly 5120 KB
    [InlineData(5_242_881, false)]  // rounds up to 5121 KB
    public void Size_limit_is_5120_KB(long bytes, bool allowed) => Assert.Equal(allowed, FileUploadPolicy.IsSizeAllowed(bytes));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1024, 1)]
    [InlineData(1025, 2)]
    [InlineData(5_242_880, 5120)]
    public void Size_in_KB_is_rounded_up(long bytes, int kb) => Assert.Equal(kb, FileUploadPolicy.SizeKb(bytes));

    [Fact]
    public void Content_must_match_the_extension()
    {
        Assert.True(FileUploadPolicy.MatchesContent("pdf", Pdf));
        Assert.True(FileUploadPolicy.MatchesContent("jpg", Jpg));
        Assert.True(FileUploadPolicy.MatchesContent("png", Png));
        Assert.False(FileUploadPolicy.MatchesContent("pdf", Png));
        Assert.False(FileUploadPolicy.MatchesContent("png", Jpg));
        Assert.False(FileUploadPolicy.MatchesContent("pdf", Exe));
    }

    [Fact]
    public void A_program_file_renamed_to_pdf_is_refused()
    {
        var problem = FileUploadPolicy.Check("virus.pdf", 4096, Exe);
        Assert.Equal("FILE_TYPE_INVALID", problem?.Code);
    }

    [Fact]
    public void A_zero_byte_file_is_refused() => Assert.Equal("FILE_EMPTY", FileUploadPolicy.Check("a.pdf", 0, Pdf)?.Code);

    [Fact]
    public void A_6_MB_file_is_refused() => Assert.Equal("FILE_TOO_LARGE", FileUploadPolicy.Check("a.pdf", 6 * 1024 * 1024, Pdf)?.Code);

    [Fact]
    public void A_valid_file_passes() => Assert.Null(FileUploadPolicy.Check("a.pdf", 200_000, Pdf));

    [Fact]
    public void A_wrong_extension_is_reported_before_the_size() =>
        Assert.Equal("FILE_TYPE_INVALID", FileUploadPolicy.Check("a.exe", 6 * 1024 * 1024, Exe)?.Code);
}
