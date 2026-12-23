using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Creates an applicant account (US-01).</summary>
    /// <remarks>The password must have at least 8 characters. A repeated email or national ID is refused with a 409 that names the value.</remarks>
    /// <response code="201">Account created.</response>
    /// <response code="400">A field is missing or invalid, for example a password shorter than 8 characters.</response>
    /// <response code="409">The email or the national ID is already registered.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = await auth.RegisterApplicantAsync(request, ct);
        return Created("/api/auth/me", user);
    }

    /// <summary>Logs in and returns a token (US-02).</summary>
    /// <remarks>Paste the token into the Authorize button. Wrong credentials and deactivated accounts give the same 401 message.</remarks>
    /// <response code="200">Token, role and name.</response>
    /// <response code="401">Invalid email or password.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await auth.LoginAsync(request, ct));

    /// <summary>Returns the signed-in user.</summary>
    /// <response code="200">The account of the token owner.</response>
    /// <response code="401">No token, an invalid token, or the account is deactivated.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken ct) =>
        Ok(await auth.GetProfileAsync(currentUser.UserId, ct));
}
