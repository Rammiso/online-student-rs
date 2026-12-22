namespace OnlineSrs.Api.Data.Entities;

public class Department
{
    public short DepartmentId { get; set; }
    public string DepartmentName { get; set; } = null!;
}

/// <summary>Maps to the "Program" table. Named AcademicProgram so it cannot clash with the Program entry-point class.</summary>
public class AcademicProgram
{
    public int ProgramId { get; set; }
    public short DepartmentId { get; set; }
    public string ProgramName { get; set; } = null!;
    public byte DurationYears { get; set; }
    public decimal MinGrade12Result { get; set; }
    public bool IsActive { get; set; } = true;

    public Department Department { get; set; } = null!;
}

public class DocumentType
{
    public short DocumentTypeId { get; set; }
    public string DocumentName { get; set; } = null!;
}

public class ProgramRequirement
{
    public int ProgramId { get; set; }
    public short DocumentTypeId { get; set; }

    public AcademicProgram Program { get; set; } = null!;
    public DocumentType DocumentType { get; set; } = null!;
}

public class Intake
{
    public int IntakeId { get; set; }
    public int ProgramId { get; set; }
    public string AcademicYear { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly ApplicationDeadline { get; set; }
    public short Capacity { get; set; }

    public AcademicProgram Program { get; set; } = null!;
}
