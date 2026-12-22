using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Data.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Role", t => t.HasCheckConstraint("CK_Role_RoleName",
            "[RoleName] IN (N'Applicant', N'Registrar Officer', N'Administrator')"));
        b.HasKey(x => x.RoleId);
        b.Property(x => x.RoleId).HasColumnType("tinyint").ValueGeneratedNever();
        b.Property(x => x.RoleName).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.RoleName).IsUnique().HasDatabaseName("UX_Role_RoleName");

        b.HasData(
            new Role { RoleId = 1, RoleName = "Applicant" },
            new Role { RoleId = 2, RoleName = "Registrar Officer" },
            new Role { RoleId = 3, RoleName = "Administrator" });
    }
}

public class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> b)
    {
        b.ToTable("UserAccount");
        b.HasKey(x => x.UserId);
        b.Property(x => x.UserId).UseIdentityColumn();
        b.Property(x => x.RoleId).HasColumnType("tinyint");
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(150).IsRequired();
        b.Property(x => x.NationalId).HasMaxLength(30);
        b.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
        // HasSentinel(true): without it EF treats false (the CLR default) as "not set" and the column default 1 would win.
        b.Property(x => x.IsActive).HasDefaultValue(true).HasSentinel(true);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UX_UserAccount_Email");
        b.HasIndex(x => x.NationalId).IsUnique().HasDatabaseName("UX_UserAccount_NationalId")
            .HasFilter("[NationalId] IS NOT NULL");

        b.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> b)
    {
        b.ToTable("Region");
        b.HasKey(x => x.RegionId);
        // The dictionary lists no IDENTITY for RegionId, so the ids are fixed by the seed data.
        b.Property(x => x.RegionId).HasColumnType("tinyint").ValueGeneratedNever();
        b.Property(x => x.RegionName).HasMaxLength(60).IsRequired();
        b.HasIndex(x => x.RegionName).IsUnique().HasDatabaseName("UX_Region_RegionName");

        b.HasData(LocationSeed.Regions.Select(r => new Region { RegionId = r.Id, RegionName = r.Name }));
    }
}

public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> b)
    {
        b.ToTable("Zone");
        b.HasKey(x => x.ZoneId);
        b.Property(x => x.ZoneId).HasColumnType("smallint").UseIdentityColumn();
        b.Property(x => x.RegionId).HasColumnType("tinyint");
        b.Property(x => x.ZoneName).HasMaxLength(80).IsRequired();
        b.HasIndex(x => new { x.RegionId, x.ZoneName }).IsUnique().HasDatabaseName("UX_Zone_Region_ZoneName");

        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.Restrict);

        b.HasData(LocationSeed.Zones.Select(z => new Zone { ZoneId = z.Id, RegionId = z.RegionId, ZoneName = z.Name }));
    }
}

public class ApplicantProfileConfiguration : IEntityTypeConfiguration<ApplicantProfile>
{
    public void Configure(EntityTypeBuilder<ApplicantProfile> b)
    {
        b.ToTable("ApplicantProfile", t =>
        {
            t.HasCheckConstraint("CK_ApplicantProfile_DateOfBirth", "[DateOfBirth] <= CAST(SYSUTCDATETIME() AS date)");
            t.HasCheckConstraint("CK_ApplicantProfile_Gender", "[Gender] IN (N'Male', N'Female')");
            t.HasCheckConstraint("CK_ApplicantProfile_GraduationYear", "[GraduationYear] BETWEEN 2000 AND 2100");
            t.HasCheckConstraint("CK_ApplicantProfile_Grade12Result", "[Grade12Result] BETWEEN 0 AND 700");
        });
        b.HasKey(x => x.UserId);
        b.Property(x => x.UserId).ValueGeneratedNever();
        b.Property(x => x.DateOfBirth).HasColumnType("date");
        b.Property(x => x.Gender).HasMaxLength(10).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        b.Property(x => x.ZoneId).HasColumnType("smallint");
        b.Property(x => x.PreviousSchool).HasMaxLength(150).IsRequired();
        b.Property(x => x.GraduationYear).HasColumnType("smallint");
        b.Property(x => x.Grade12Result).HasPrecision(5, 2);
        b.Property(x => x.UpdatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.User).WithOne().HasForeignKey<ApplicantProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Zone).WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);
    }
}
