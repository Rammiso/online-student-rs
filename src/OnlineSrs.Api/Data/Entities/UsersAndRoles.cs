namespace OnlineSrs.Api.Data.Entities;

public class Role
{
    public byte RoleId { get; set; }
    public string RoleName { get; set; } = null!;
}

public class UserAccount
{
    public int UserId { get; set; }
    public byte RoleId { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? NationalId { get; set; }
    public string PasswordHash { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public Role Role { get; set; } = null!;
}

public class Region
{
    public byte RegionId { get; set; }
    public string RegionName { get; set; } = null!;
}

public class Zone
{
    public short ZoneId { get; set; }
    public byte RegionId { get; set; }
    public string ZoneName { get; set; } = null!;

    public Region Region { get; set; } = null!;
}

public class ApplicantProfile
{
    public int UserId { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = null!;
    public string Phone { get; set; } = null!;
    public short ZoneId { get; set; }
    public string PreviousSchool { get; set; } = null!;
    public short GraduationYear { get; set; }
    public decimal Grade12Result { get; set; }
    public DateTime UpdatedAt { get; set; }

    public UserAccount User { get; set; } = null!;
    public Zone Zone { get; set; } = null!;
}
