using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public interface IAuthService
{
    Task<UserResponse> RegisterApplicantAsync(RegisterRequest request, CancellationToken ct);
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<UserResponse> GetProfileAsync(int userId, CancellationToken ct);
}

public sealed class AuthService(AppDbContext db, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
    // Verified when the email is unknown, so a missing account takes as long as a wrong password.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("not-a-real-password", 11);

    public async Task<UserResponse> RegisterApplicantAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = EmailNormalizer.Normalize(request.Email!);
        var nationalId = request.NationalId!.Trim();

        if (await db.UserAccounts.AnyAsync(u => u.Email == email, ct))
        {
            throw DuplicateCheck.EmailInUse();
        }

        if (await db.UserAccounts.AnyAsync(u => u.NationalId == nationalId, ct))
        {
            throw DuplicateCheck.NationalIdInUse();
        }

        var user = new UserAccount
        {
            RoleId = RoleIds.Applicant,
            FullName = request.FullName!.Trim(),
            Email = email,
            NationalId = nationalId,
            PasswordHash = hasher.Hash(request.Password!)
        };
        db.UserAccounts.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DuplicateCheck.FromUniqueViolation(ex) is { } conflict)
        {
            throw conflict;
        }

        return ToResponse(user, RoleNames.Applicant);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = EmailNormalizer.Normalize(request.Email!);
        var user = await db.UserAccounts.Include(u => u.Role).SingleOrDefaultAsync(u => u.Email == email, ct);

        var passwordOk = hasher.Verify(request.Password!, user?.PasswordHash ?? DummyHash);
        if (user is null || !passwordOk || !user.IsActive)
        {
            // One message for every failure: wrong email, wrong password and deactivated account (US-02, US-20).
            throw new AppException(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated,
                "Invalid email or password.");
        }

        var issued = tokens.Create(user, user.Role.RoleName);
        return new LoginResponse(issued.Token, issued.ExpiresAtUtc, user.UserId, user.FullName, user.Role.RoleName);
    }

    public async Task<UserResponse> GetProfileAsync(int userId, CancellationToken ct)
    {
        var user = await db.UserAccounts.Include(u => u.Role).SingleOrDefaultAsync(u => u.UserId == userId, ct);
        if (user is null || !user.IsActive)
        {
            throw new AppException(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated, "Authentication required.");
        }

        return ToResponse(user, user.Role.RoleName);
    }

    private static UserResponse ToResponse(UserAccount u, string role) =>
        new(u.UserId, u.FullName, u.Email, u.NationalId, role, u.IsActive, u.CreatedAt);
}
