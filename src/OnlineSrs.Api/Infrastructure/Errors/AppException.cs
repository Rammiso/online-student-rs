namespace OnlineSrs.Api.Infrastructure.Errors;

/// <summary>
/// An expected failure that the API reports to the caller with a specific HTTP status and rule code.
/// Services throw it; <see cref="GlobalExceptionHandler"/> turns it into a <c>ProblemDetails</c> response.
/// </summary>
public class AppException(int statusCode, string code, string message, IReadOnlyDictionary<string, object?>? extensions = null)
    : Exception(message)
{
    /// <summary>Extra fields for the error body, for example the list of missing documents.</summary>
    public IReadOnlyDictionary<string, object?>? Extensions { get; } = extensions;

    public int StatusCode { get; } = statusCode;

    public string Code { get; } = code;
}
