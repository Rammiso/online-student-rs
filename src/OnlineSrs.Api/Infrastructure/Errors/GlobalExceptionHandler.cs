using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OnlineSrs.Api.Infrastructure.Errors;

/// <summary>
/// Last line of the error contract: every exception becomes <c>application/problem+json</c>
/// with a <c>code</c> and a <c>traceId</c>. Unexpected exceptions are logged and reported
/// with a generic message, so internal details never reach the client.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        if (exception is AppException appException)
        {
            problem = new ProblemDetails
            {
                Status = appException.StatusCode,
                Title = ReasonPhrase(appException.StatusCode),
                Detail = appException.Message
            };
            problem.Extensions["code"] = appException.Code;
            foreach (var (key, value) in appException.Extensions ?? new Dictionary<string, object?>())
            {
                problem.Extensions[key] = value;
            }
        }
        else
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail = "The request could not be completed. Please try again later."
            };
            problem.Extensions["code"] = ErrorCodes.InternalError;
        }

        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = problem.Status!.Value;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, options: null,
            contentType: "application/problem+json", cancellationToken);
        return true;
    }

    private static string ReasonPhrase(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Validation failed.",
        StatusCodes.Status401Unauthorized => "Authentication required.",
        StatusCodes.Status403Forbidden => "Access denied.",
        StatusCodes.Status404NotFound => "Not found.",
        StatusCodes.Status409Conflict => "Conflict with the current state.",
        StatusCodes.Status422UnprocessableEntity => "A business rule was not satisfied.",
        _ => "Request failed."
    };
}
