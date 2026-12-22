using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("Notification", t => t.HasCheckConstraint("CK_Notification_EmailStatus",
            "[EmailStatus] IN (N'Pending', N'Sent', N'Failed')"));
        b.HasKey(x => x.NotificationId);
        b.Property(x => x.NotificationId).UseIdentityColumn();
        b.Property(x => x.Message).HasMaxLength(400).IsRequired();
        b.Property(x => x.IsRead).HasDefaultValue(false);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.EmailStatus).HasMaxLength(10).IsRequired().HasDefaultValue("Pending");
        b.Property(x => x.EmailSentAt).HasColumnType("datetime2");
        b.Property(x => x.EmailError).HasMaxLength(300);
        b.HasIndex(x => x.HistoryId).IsUnique().HasDatabaseName("UX_Notification_HistoryId");

        b.HasOne(x => x.History).WithOne().HasForeignKey<Notification>(x => x.HistoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> b)
    {
        b.ToTable("Enrollment");
        b.HasKey(x => x.EnrollmentId);
        b.Property(x => x.EnrollmentId).UseIdentityColumn();
        b.Property(x => x.StudentId).HasMaxLength(20).IsRequired();
        b.Property(x => x.EnrolledAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => x.ApplicationId).IsUnique().HasDatabaseName("UX_Enrollment_ApplicationId");
        b.HasIndex(x => x.StudentId).IsUnique().HasDatabaseName("UX_Enrollment_StudentId");

        b.HasOne(x => x.Application).WithOne().HasForeignKey<Enrollment>(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
    }
}
