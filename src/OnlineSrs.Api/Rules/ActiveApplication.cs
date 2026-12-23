using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Rules;

/// <summary>
/// An application is active unless it is Rejected or Declined (BR-01). Same rule as the filter of
/// the database index UX_Application_Active.
/// </summary>
public static class ActiveApplication
{
    public static bool IsActive(byte statusId) => statusId != StatusIds.Rejected && statusId != StatusIds.Declined;
}
