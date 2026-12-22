namespace OnlineSrs.Api.Data.Entities;

/// <summary>The fixed Role ids and names (Deliverable 2, section 5).</summary>
public static class RoleIds
{
    public const byte Applicant = 1;
    public const byte RegistrarOfficer = 2;
    public const byte Administrator = 3;
}

/// <summary>Role names as stored in the Role table and as used in the token and in <c>[Authorize(Roles = ...)]</c>.</summary>
public static class RoleNames
{
    public const string Applicant = "Applicant";
    public const string RegistrarOfficer = "Registrar Officer";
    public const string Administrator = "Administrator";
}
