using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Infrastructure.Security;

namespace OnlineSrs.Api.Services;

/// <summary>
/// The one place that decides which applications the signed-in applicant may see. Every applicant read
/// starts from <see cref="Owned"/>, so another applicant's application is simply "not found" (US-08).
/// </summary>
public sealed class ApplicationAccess(AppDbContext db, ICurrentUser currentUser)
{
    public int UserId => currentUser.UserId;

    public IQueryable<Application> Owned() => db.Applications.Where(a => a.ApplicantId == currentUser.UserId);
}
