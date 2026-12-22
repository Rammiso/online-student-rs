using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Data;

public static class ApplicationQueries
{
    /// <summary>Applications that take a seat: Approved and Enrolled (Deliverable 2, section 2.5; BR-03).</summary>
    public static IQueryable<Application> TakingASeat(this IQueryable<Application> applications) =>
        applications.Where(a => a.StatusId == StatusIds.Approved || a.StatusId == StatusIds.Enrolled);
}
