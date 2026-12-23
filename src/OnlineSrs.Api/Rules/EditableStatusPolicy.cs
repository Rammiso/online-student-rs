using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Rules;

/// <summary>BR-05: the applicant can change an application and its documents only in Draft or Returned for Correction.</summary>
public static class EditableStatusPolicy
{
    public static bool CanEdit(byte statusId) => statusId is StatusIds.Draft or StatusIds.ReturnedForCorrection;
}
