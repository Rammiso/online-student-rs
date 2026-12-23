using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public interface IRegistrarService
{
    Task<RegistrarResponse> CreateAsync(CreateRegistrarRequest request, CancellationToken ct);
    Task<IReadOnlyList<RegistrarResponse>> ListAsync(CancellationToken ct);
    Task<RegistrarResponse> SetActiveAsync(int userId, bool isActive, CancellationToken ct);
}

public sealed class RegistrarService(AppDbContext db, IPasswordHasher hasher) : IRegistrarService
{
    public async Task<RegistrarResponse> CreateAsync(CreateRegistrarRequest request, CancellationToken ct)
    {
        var email = EmailNormalizer.Normalize(request.Email!);
        if (await db.UserAccounts.AnyAsync(u => u.Email == email, ct))
        {
            throw DuplicateCheck.EmailInUse();
        }

        var user = new UserAccount
        {
            RoleId = RoleIds.RegistrarOfficer,
            FullName = request.FullName!.Trim(),
            Email = email,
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

        return ToResponse(user);
    }

    public async Task<IReadOnlyList<RegistrarResponse>> ListAsync(CancellationToken ct) =>
        await db.UserAccounts
            .Where(u => u.RoleId == RoleIds.RegistrarOfficer)
            .OrderBy(u => u.FullName).ThenBy(u => u.UserId)
            .Select(u => new RegistrarResponse(u.UserId, u.FullName, u.Email, u.IsActive, u.CreatedAt))
            .ToListAsync(ct);

    public async Task<RegistrarResponse> SetActiveAsync(int userId, bool isActive, CancellationToken ct)
    {
        // Only registrar accounts can be changed here, so an administrator cannot lock out an administrator or an applicant.
        var user = await db.UserAccounts.SingleOrDefaultAsync(
            u => u.UserId == userId && u.RoleId == RoleIds.RegistrarOfficer, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Registrar account not found.");

        user.IsActive = isActive;
        await db.SaveChangesAsync(ct);
        return ToResponse(user);
    }

    private static RegistrarResponse ToResponse(UserAccount u) => new(u.UserId, u.FullName, u.Email, u.IsActive, u.CreatedAt);
}
