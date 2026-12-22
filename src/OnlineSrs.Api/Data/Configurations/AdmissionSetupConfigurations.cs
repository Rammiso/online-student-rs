using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Data.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("Department");
        b.HasKey(x => x.DepartmentId);
        b.Property(x => x.DepartmentId).HasColumnType("smallint").UseIdentityColumn();
        b.Property(x => x.DepartmentName).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.DepartmentName).IsUnique().HasDatabaseName("UX_Department_DepartmentName");
    }
}

public class AcademicProgramConfiguration : IEntityTypeConfiguration<AcademicProgram>
{
    public void Configure(EntityTypeBuilder<AcademicProgram> b)
    {
        b.ToTable("Program", t =>
        {
            t.HasCheckConstraint("CK_Program_DurationYears", "[DurationYears] BETWEEN 1 AND 8");
            t.HasCheckConstraint("CK_Program_MinGrade12Result", "[MinGrade12Result] BETWEEN 0 AND 700");
        });
        b.HasKey(x => x.ProgramId);
        b.Property(x => x.ProgramId).UseIdentityColumn();
        b.Property(x => x.DepartmentId).HasColumnType("smallint");
        b.Property(x => x.ProgramName).HasMaxLength(120).IsRequired();
        b.Property(x => x.DurationYears).HasColumnType("tinyint");
        b.Property(x => x.MinGrade12Result).HasPrecision(5, 2);
        b.Property(x => x.IsActive).HasDefaultValue(true).HasSentinel(true);
        b.HasIndex(x => x.ProgramName).IsUnique().HasDatabaseName("UX_Program_ProgramName");

        b.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> b)
    {
        b.ToTable("DocumentType");
        b.HasKey(x => x.DocumentTypeId);
        b.Property(x => x.DocumentTypeId).HasColumnType("smallint").UseIdentityColumn();
        b.Property(x => x.DocumentName).HasMaxLength(80).IsRequired();
        b.HasIndex(x => x.DocumentName).IsUnique().HasDatabaseName("UX_DocumentType_DocumentName");

        b.HasData(
            new DocumentType { DocumentTypeId = 1, DocumentName = "Grade 12 certificate" },
            new DocumentType { DocumentTypeId = 2, DocumentName = "Grade 12 national exam result" },
            new DocumentType { DocumentTypeId = 3, DocumentName = "National ID copy" },
            new DocumentType { DocumentTypeId = 4, DocumentName = "Passport size photo" });
    }
}

public class ProgramRequirementConfiguration : IEntityTypeConfiguration<ProgramRequirement>
{
    public void Configure(EntityTypeBuilder<ProgramRequirement> b)
    {
        b.ToTable("ProgramRequirement");
        b.HasKey(x => new { x.ProgramId, x.DocumentTypeId });
        b.Property(x => x.DocumentTypeId).HasColumnType("smallint");

        b.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.DocumentType).WithMany().HasForeignKey(x => x.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class IntakeConfiguration : IEntityTypeConfiguration<Intake>
{
    public void Configure(EntityTypeBuilder<Intake> b)
    {
        b.ToTable("Intake", t =>
        {
            t.HasCheckConstraint("CK_Intake_AcademicYear",
                "[AcademicYear] LIKE '[0-9][0-9][0-9][0-9]/[0-9][0-9][0-9][0-9]'");
            t.HasCheckConstraint("CK_Intake_Deadline", "[ApplicationDeadline] < [StartDate]");
            t.HasCheckConstraint("CK_Intake_Capacity", "[Capacity] > 0");
        });
        b.HasKey(x => x.IntakeId);
        b.Property(x => x.IntakeId).UseIdentityColumn();
        b.Property(x => x.AcademicYear).HasMaxLength(9).IsRequired();
        b.Property(x => x.StartDate).HasColumnType("date");
        b.Property(x => x.ApplicationDeadline).HasColumnType("date");
        b.Property(x => x.Capacity).HasColumnType("smallint");
        b.HasIndex(x => new { x.ProgramId, x.AcademicYear }).IsUnique().HasDatabaseName("UX_Intake_Program_AcademicYear");

        b.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict);
    }
}
