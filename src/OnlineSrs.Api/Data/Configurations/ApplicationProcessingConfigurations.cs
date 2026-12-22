using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Data.Configurations;

public class ApplicationStatusConfiguration : IEntityTypeConfiguration<ApplicationStatus>
{
    public void Configure(EntityTypeBuilder<ApplicationStatus> b)
    {
        b.ToTable("ApplicationStatus");
        b.HasKey(x => x.StatusId);
        b.Property(x => x.StatusId).HasColumnType("tinyint").ValueGeneratedNever();
        b.Property(x => x.StatusName).HasMaxLength(30).IsRequired();
        b.Property(x => x.IsFinal).HasDefaultValue(false);
        b.HasIndex(x => x.StatusName).IsUnique().HasDatabaseName("UX_ApplicationStatus_StatusName");

        b.HasData(
            new ApplicationStatus { StatusId = StatusIds.Draft, StatusName = "Draft", IsFinal = false },
            new ApplicationStatus { StatusId = StatusIds.Submitted, StatusName = "Submitted", IsFinal = false },
            new ApplicationStatus { StatusId = StatusIds.UnderReview, StatusName = "Under Review", IsFinal = false },
            new ApplicationStatus { StatusId = StatusIds.ReturnedForCorrection, StatusName = "Returned for Correction", IsFinal = false },
            new ApplicationStatus { StatusId = StatusIds.Approved, StatusName = "Approved", IsFinal = false },
            new ApplicationStatus { StatusId = StatusIds.Rejected, StatusName = "Rejected", IsFinal = true },
            new ApplicationStatus { StatusId = StatusIds.Waitlisted, StatusName = "Waitlisted", IsFinal = false },
            new ApplicationStatus { StatusId = StatusIds.Enrolled, StatusName = "Enrolled", IsFinal = true },
            new ApplicationStatus { StatusId = StatusIds.Declined, StatusName = "Declined", IsFinal = true });
    }
}

public class StatusTransitionConfiguration : IEntityTypeConfiguration<StatusTransition>
{
    public void Configure(EntityTypeBuilder<StatusTransition> b)
    {
        b.ToTable("StatusTransition", t => t.HasCheckConstraint("CK_StatusTransition_Different",
            "[FromStatusId] <> [ToStatusId]"));
        b.HasKey(x => new { x.FromStatusId, x.ToStatusId });
        b.Property(x => x.FromStatusId).HasColumnType("tinyint");
        b.Property(x => x.ToStatusId).HasColumnType("tinyint");

        b.HasOne(x => x.FromStatus).WithMany().HasForeignKey(x => x.FromStatusId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ToStatus).WithMany().HasForeignKey(x => x.ToStatusId).OnDelete(DeleteBehavior.Restrict);

        b.HasData(
            T(StatusIds.Draft, StatusIds.Submitted),
            T(StatusIds.Submitted, StatusIds.UnderReview),
            T(StatusIds.UnderReview, StatusIds.Approved),
            T(StatusIds.UnderReview, StatusIds.Rejected),
            T(StatusIds.UnderReview, StatusIds.Waitlisted),
            T(StatusIds.UnderReview, StatusIds.ReturnedForCorrection),
            T(StatusIds.ReturnedForCorrection, StatusIds.Submitted),
            T(StatusIds.Waitlisted, StatusIds.Approved),
            T(StatusIds.Approved, StatusIds.Enrolled),
            T(StatusIds.Approved, StatusIds.Declined));
    }

    private static StatusTransition T(byte from, byte to) => new() { FromStatusId = from, ToStatusId = to };
}

public class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> b)
    {
        b.ToTable("Application", t => t.HasCheckConstraint("CK_Application_TrackingNumber",
            "[TrackingNumber] LIKE 'APP-%'"));
        b.HasKey(x => x.ApplicationId);
        b.Property(x => x.ApplicationId).UseIdentityColumn();
        b.Property(x => x.TrackingNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.StatusId).HasColumnType("tinyint").HasDefaultValue(StatusIds.Draft);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.SubmittedAt).HasColumnType("datetime2");
        b.Property(x => x.WaitlistedAt).HasColumnType("datetime2");

        b.HasIndex(x => x.TrackingNumber).IsUnique().HasDatabaseName("UX_Application_TrackingNumber");
        // BR-01: one active application per applicant and intake (Rejected = 6 and Declined = 9 are not active).
        // SQL Server does not allow IN / NOT IN in a filtered index, so the filter is written with <> and AND.
        b.HasIndex(x => new { x.ApplicantId, x.IntakeId }).IsUnique().HasDatabaseName("UX_Application_Active")
            .HasFilter("[StatusId] <> 6 AND [StatusId] <> 9");

        b.HasOne(x => x.Applicant).WithMany().HasForeignKey(x => x.ApplicantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Intake).WithMany().HasForeignKey(x => x.IntakeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Status).WithMany().HasForeignKey(x => x.StatusId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ApplicationDocumentConfiguration : IEntityTypeConfiguration<ApplicationDocument>
{
    public void Configure(EntityTypeBuilder<ApplicationDocument> b)
    {
        b.ToTable("ApplicationDocument", t =>
        {
            t.HasCheckConstraint("CK_ApplicationDocument_FileExtension", "[FileExtension] IN (N'pdf', N'jpg', N'png')");
            t.HasCheckConstraint("CK_ApplicationDocument_FileSizeKb", "[FileSizeKb] BETWEEN 1 AND 5120");
            t.HasCheckConstraint("CK_ApplicationDocument_VerificationStatus",
                "[VerificationStatus] IN (N'Pending', N'Verified', N'Not Valid')");
        });
        b.HasKey(x => x.DocumentId);
        b.Property(x => x.DocumentId).UseIdentityColumn();
        b.Property(x => x.DocumentTypeId).HasColumnType("smallint");
        b.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.StoredFilePath).HasMaxLength(400).IsRequired();
        b.Property(x => x.FileExtension).HasMaxLength(4).IsRequired();
        b.Property(x => x.UploadedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.VerificationStatus).HasMaxLength(15).IsRequired().HasDefaultValue("Pending");
        b.Property(x => x.ReviewNote).HasMaxLength(300);
        b.Property(x => x.VerifiedAt).HasColumnType("datetime2");
        b.HasIndex(x => new { x.ApplicationId, x.DocumentTypeId }).IsUnique()
            .HasDatabaseName("UX_ApplicationDocument_Application_DocumentType");

        b.HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.DocumentType).WithMany().HasForeignKey(x => x.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Verifier).WithMany().HasForeignKey(x => x.VerifiedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ApplicationStatusHistoryConfiguration : IEntityTypeConfiguration<ApplicationStatusHistory>
{
    public void Configure(EntityTypeBuilder<ApplicationStatusHistory> b)
    {
        // BR-08: moving to Returned for Correction (4) or Rejected (6) needs a non-empty note.
        // The explicit IS NOT NULL matters: a NULL note would make the whole check UNKNOWN, and SQL Server accepts UNKNOWN.
        b.ToTable("ApplicationStatusHistory", t => t.HasCheckConstraint("CK_History_Note",
            "[ToStatusId] NOT IN (4, 6) OR ([Note] IS NOT NULL AND LEN(LTRIM(RTRIM([Note]))) > 0)"));
        b.HasKey(x => x.HistoryId);
        b.Property(x => x.HistoryId).UseIdentityColumn();
        b.Property(x => x.FromStatusId).HasColumnType("tinyint");
        b.Property(x => x.ToStatusId).HasColumnType("tinyint");
        b.Property(x => x.ChangedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.Note).HasMaxLength(500);

        b.HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.FromStatus).WithMany().HasForeignKey(x => x.FromStatusId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ToStatus).WithMany().HasForeignKey(x => x.ToStatusId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ChangedByUser).WithMany().HasForeignKey(x => x.ChangedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
