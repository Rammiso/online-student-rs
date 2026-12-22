using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using OnlineSrs.Api.Infrastructure.Errors;

namespace OnlineSrs.Tests;

public class GlobalExceptionHandlerTests
{
    private static async Task<(DefaultHttpContext Context, JsonElement Body, bool Handled)> RunAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Response.Body);
        return (context, body, handled);
    }

    [Fact]
    public async Task AppException_keeps_its_status_and_rule_code()
    {
        var (context, body, handled) = await RunAsync(
            new AppException(StatusCodes.Status422UnprocessableEntity, "BR-02", "The application deadline has passed."));

        Assert.True(handled);
        Assert.Equal(422, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.Equal(422, body.GetProperty("status").GetInt32());
        Assert.Equal("BR-02", body.GetProperty("code").GetString());
        Assert.Equal("The application deadline has passed.", body.GetProperty("detail").GetString());
        Assert.True(body.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Unexpected_exception_returns_500_without_leaking_details()
    {
        var (context, body, handled) = await RunAsync(
            new InvalidOperationException("secret connection string Password=hunter2"));

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("INTERNAL_ERROR", body.GetProperty("code").GetString());
        Assert.DoesNotContain("hunter2", body.GetRawText());
        Assert.DoesNotContain("InvalidOperationException", body.GetRawText());
    }

    [Theory]
    [InlineData(400, "VALIDATION_FAILED")]
    [InlineData(401, "UNAUTHENTICATED")]
    [InlineData(403, "FORBIDDEN")]
    [InlineData(404, "NOT_FOUND")]
    [InlineData(409, "CONFLICT")]
    [InlineData(422, "RULE_VIOLATION")]
    [InlineData(500, "INTERNAL_ERROR")]
    public void ErrorCodes_maps_status_codes(int status, string expected)
    {
        Assert.Equal(expected, ErrorCodes.ForStatus(status));
    }
}
