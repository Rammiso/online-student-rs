using OnlineSrs.Api.Infrastructure.Errors;

namespace OnlineSrs.Api.Infrastructure.Security;

/// <summary>The signed-in user, read from the token claims of the current request.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The user id. Throws a 401 when nobody is signed in.</summary>
    int UserId { get; }

    string Role { get; }
}

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private System.Security.Claims.ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int UserId =>
        int.TryParse(Principal?.FindFirst(AppClaims.UserId)?.Value, out var id)
            ? id
            : throw new AppException(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated, "Authentication required.");

    public string Role => Principal?.FindFirst(AppClaims.Role)?.Value ?? "";
}
