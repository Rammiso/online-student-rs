using System.Net.Http.Json;
using System.Net;
using System.Text;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Export;
using OnlineSrs.Api.Infrastructure.Pdf;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Tests;

public class WaitlistOrderTests
{
    private static readonly DateTime T0 = new(2027, 1, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_earliest_waitlisted_applicant_is_picked()
    {
        var next = WaitlistOrder.PickNext([new(10, T0.AddHours(2)), new(11, T0), new(12, T0.AddHours(1))]);
        Assert.Equal(11, next?.ApplicationId);
    }

    [Fact]
    public void Equal_times_are_decided_by_the_lower_application_id()
    {
        var next = WaitlistOrder.PickNext([new(30, T0), new(20, T0), new(25, T0)]);
        Assert.Equal(20, next?.ApplicationId);
    }

    [Fact]
    public void An_empty_waitlist_gives_nobody() => Assert.Null(WaitlistOrder.PickNext([]));

    [Fact]
    public void The_order_does_not_depend_on_application_id_when_times_differ() =>
        Assert.Equal(99, WaitlistOrder.PickNext([new(1, T0.AddMinutes(5)), new(99, T0)])?.ApplicationId);
}

public class StudentIdGeneratorTests
{
    [Theory]
    [InlineData(2027, 4217, "STU-2027-004217")]
    [InlineData(2027, 0, "STU-2027-000000")]
    [InlineData(2030, 999999, "STU-2030-999999")]
    public void Format(int year, int number, string expected) => Assert.Equal(expected, StudentIdGenerator.Format(year, number));

    [Fact]
    public void Generated_ids_match_the_format_and_fit_the_column()
    {
        for (var i = 0; i < 200; i++)
        {
            var id = StudentIdGenerator.Generate(TimeProvider.System);
            Assert.Matches(@"^STU-\d{4}-\d{6}$", id);
            Assert.True(id.Length <= 20); // StudentId is NVARCHAR(20)
        }
    }
}

public class SeatResponsePolicyTests
{
    [Theory]
    [InlineData(StatusIds.Approved, true)]
    [InlineData(StatusIds.Draft, false)]
    [InlineData(StatusIds.Submitted, false)]
    [InlineData(StatusIds.UnderReview, false)]
    [InlineData(StatusIds.ReturnedForCorrection, false)]
    [InlineData(StatusIds.Rejected, false)]
    [InlineData(StatusIds.Waitlisted, false)]
    [InlineData(StatusIds.Enrolled, false)]
    [InlineData(StatusIds.Declined, false)]
    public void Accept_and_decline_are_offered_only_from_Approved(byte status, bool offered) =>
        Assert.Equal(offered, SeatResponsePolicy.CanRespondToSeat(status));

    [Theory]
    [InlineData(StatusIds.Approved, true)]
    [InlineData(StatusIds.Enrolled, true)]
    [InlineData(StatusIds.Draft, false)]
    [InlineData(StatusIds.Submitted, false)]
    [InlineData(StatusIds.UnderReview, false)]
    [InlineData(StatusIds.ReturnedForCorrection, false)]
    [InlineData(StatusIds.Rejected, false)]
    [InlineData(StatusIds.Waitlisted, false)]
    [InlineData(StatusIds.Declined, false)]
    public void The_letter_exists_only_for_Approved_and_Enrolled(byte status, bool available) =>
        Assert.Equal(available, SeatResponsePolicy.CanDownloadAdmissionLetter(status));

    [Fact]
    public void Enrolled_and_Declined_applications_cannot_move_any_more()
    {
        Assert.False(TransitionRules.IsAllowed(StatusIds.Enrolled, StatusIds.Declined));
        Assert.False(TransitionRules.IsAllowed(StatusIds.Declined, StatusIds.Approved));
        Assert.False(TransitionRules.IsAllowed(StatusIds.Enrolled, StatusIds.Enrolled));
    }
}

public class CsvWriterTests
{
    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("", "")]
    public void Text_is_quoted_and_escaped(string input, string expected) => Assert.Equal(expected, CsvWriter.Cell(input));

    [Theory]
    [InlineData("=SUM(A1:A9)", "'=SUM(A1:A9)")]
    [InlineData("+1+1", "'+1+1")]
    [InlineData("-2+3", "'-2+3")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("\tTAB", "'\tTAB")]
    public void Text_that_could_run_as_a_formula_is_neutralised(string input, string expected) =>
        Assert.Equal(expected, CsvWriter.Cell(input));

    [Fact]
    public void A_formula_with_a_comma_is_both_neutralised_and_quoted() =>
        Assert.Equal("\"'=HYPERLINK(\"\"http://x\"\",\"\"y\"\")\"", CsvWriter.Cell("=HYPERLINK(\"http://x\",\"y\")"));

    [Fact]
    public void Numbers_and_null_are_written_plainly()
    {
        Assert.Equal("30", CsvWriter.Cell(30));
        Assert.Equal("-1", CsvWriter.Cell(-1));
        Assert.Equal("450.5", CsvWriter.Cell(450.5m));
        Assert.Equal("", CsvWriter.Cell(null));
    }

    [Fact]
    public void Rows_end_with_CRLF() =>
        Assert.Equal("a,b\r\n1,2\r\n", CsvWriter.Write([new object?[] { "a", "b" }, new object?[] { 1, 2 }]));
}

public class PdfTests
{
    private static bool IsPdf(byte[] bytes) => bytes.Length > 100 && Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-";

    [Fact]
    public void The_admission_letter_is_a_pdf()
    {
        var pdf = PdfDocuments.AdmissionLetter(new AdmissionLetterModel("Abebe Kebede", "BSc Software Engineering",
            "Computing and Informatics", 4, "2027/2028", new DateOnly(2027, 9, 1), "APP-2027-00123", "STU-2027-000001", new DateOnly(2027, 6, 1)));
        Assert.True(IsPdf(pdf));
    }

    [Fact]
    public void The_letter_works_before_enrollment_when_there_is_no_student_id() =>
        Assert.True(IsPdf(PdfDocuments.AdmissionLetter(new AdmissionLetterModel("A", "P", "D", 4, "2027/2028",
            new DateOnly(2027, 9, 1), "APP-2027-00123", null, new DateOnly(2027, 6, 1)))));

    [Fact]
    public void The_report_is_a_pdf_with_rows_and_in_the_empty_state()
    {
        string[] statuses = ["Draft", "Submitted"];
        var row = new ReportRow(1, 1, "BSc SE", "2027/2028", 30, 1, 29, 3,
            [new StatusCount(1, "Draft", 2), new StatusCount(2, "Submitted", 1)]);

        Assert.True(IsPdf(PdfDocuments.Report(new ApplicationReport(DateTime.UtcNow, 1, false, null, [row]), statuses)));
        Assert.True(IsPdf(PdfDocuments.Report(new ApplicationReport(DateTime.UtcNow, 1, true, "No applications have been made for this intake yet.", []), statuses)));
    }
}

/// <summary>Task 14: every failure is ProblemDetails with a code, including the ones the framework produces.</summary>
public class ErrorConsistencyTests(Infrastructure.ApiFactory factory) : IClassFixture<Infrastructure.ApiFactory>
{
    public static IEnumerable<object[]> Failures() =>
    [
        ["GET", "/api/does-not-exist", null!, "application/json", 404, "NOT_FOUND"],
        ["GET", "/api/auth/me", null!, "application/json", 401, "UNAUTHENTICATED"],
        ["GET", "/api/admin/registrars", "Applicant", "application/json", 403, "FORBIDDEN"],
        ["POST", "/api/auth/login", null!, "application/json", 400, "VALIDATION_FAILED"],
        ["POST", "/api/auth/register", null!, "text/plain", 415, "HTTP_415"],
        ["GET", "/api/auth/login", null!, "application/json", 405, "HTTP_405"],
        ["GET", "/api/lookups/regions/abc/zones", "Applicant", "application/json", 404, "NOT_FOUND"]
    ];

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Failure_is_problem_json_with_a_code(string method, string url, string? role, string contentType, int status, string code)
    {
        var client = factory.CreateClient();
        if (role is not null)
        {
            client.DefaultRequestHeaders.Authorization = new("Bearer", Infrastructure.TestJwt.TokenFor(role));
        }

        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
        {
            request.Content = new StringContent(contentType == "text/plain" ? "hello" : "{}", Encoding.UTF8, contentType);
        }

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();

        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.True(body.TryGetProperty("traceId", out _));
    }
}
