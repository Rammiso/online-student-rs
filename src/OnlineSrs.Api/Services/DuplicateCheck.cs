using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Infrastructure.Errors;

namespace OnlineSrs.Api.Services;

/// <summary>Turns a unique-index violation of UserAccount into the 409 the caller sees (BR-06).</summary>
internal static class DuplicateCheck
{
    /// <summary>True when the failure is a unique-index violation on the named index.</summary>
    public static bool IsUniqueViolation(DbUpdateException exception, string indexName) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 } sql
        && sql.Message.Contains(indexName, StringComparison.Ordinal);

    public static AppException EmailInUse() => new(StatusCodes.Status409Conflict, "BR-06",
        "This email is already registered.");

    public static AppException NationalIdInUse() => new(StatusCodes.Status409Conflict, "BR-06",
        "This national ID number is already registered.");

    /// <summary>Returns the matching 409, or null when the failure is something else. Covers two requests racing past the pre-check.</summary>
    public static AppException? FromUniqueViolation(DbUpdateException exception)
    {
        if (exception.InnerException is not SqlException { Number: 2601 or 2627 } sql)
        {
            return null;
        }

        if (sql.Message.Contains("UX_UserAccount_Email", StringComparison.Ordinal))
        {
            return EmailInUse();
        }

        return sql.Message.Contains("UX_UserAccount_NationalId", StringComparison.Ordinal) ? NationalIdInUse() : null;
    }
}
