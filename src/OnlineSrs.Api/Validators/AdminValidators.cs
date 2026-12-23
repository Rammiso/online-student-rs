using FluentValidation;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Validators;

public class DepartmentRequestValidator : AbstractValidator<DepartmentRequest>
{
    public DepartmentRequestValidator()
    {
        RuleFor(x => x.DepartmentName).NotEmpty().WithMessage("Department name is required.")
            .MaximumLength(100).WithMessage("Department name must be at most 100 characters.");
    }
}

public class ProgramRequestValidator : AbstractValidator<ProgramRequest>
{
    public ProgramRequestValidator()
    {
        RuleFor(x => x.DepartmentId).NotNull().WithMessage("Department is required.");
        RuleFor(x => x.ProgramName).NotEmpty().WithMessage("Program name is required.")
            .MaximumLength(120).WithMessage("Program name must be at most 120 characters.");
        RuleFor(x => x.DurationYears).NotNull().WithMessage("Duration is required.")
            .InclusiveBetween(1, 8).WithMessage("Duration must be between 1 and 8 years.");
        RuleFor(x => x.MinGrade12Result).NotNull().WithMessage("Minimum Grade 12 result is required.")
            .InclusiveBetween(0m, 700m).WithMessage("Minimum Grade 12 result must be between 0 and 700.")
            .PrecisionScale(5, 2, false).WithMessage("Minimum Grade 12 result can have at most 2 decimal places.");
    }
}

public class ProgramRequirementsRequestValidator : AbstractValidator<ProgramRequirementsRequest>
{
    public ProgramRequirementsRequestValidator()
    {
        RuleFor(x => x.DocumentTypeIds).NotNull().WithMessage("The list of document types is required (it can be empty).");
    }
}

internal static class IntakeRules
{
    public static void Apply<T>(AbstractValidator<T> v,
        Func<T, string?> academicYear, Func<T, DateOnly?> start, Func<T, DateOnly?> deadline, Func<T, int?> capacity)
    {
        v.RuleFor(x => academicYear(x)).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Academic year is required.")
            .Must(IntakePolicy.IsValidAcademicYear).WithMessage("Academic year must look like 2027/2028.")
            .OverridePropertyName("AcademicYear");
        v.RuleFor(x => start(x)).NotNull().WithMessage("Start date is required.").OverridePropertyName("StartDate");
        v.RuleFor(x => deadline(x)).NotNull().WithMessage("Application deadline is required.").OverridePropertyName("ApplicationDeadline");
        v.RuleFor(x => x).Must(x => IntakePolicy.IsDeadlineBeforeStart(deadline(x)!.Value, start(x)!.Value))
            .When(x => start(x).HasValue && deadline(x).HasValue)
            .WithMessage("The application deadline must be before the start date.")
            .OverridePropertyName("ApplicationDeadline");
        v.RuleFor(x => capacity(x)).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Capacity is required.")
            .Must(c => IntakePolicy.IsValidCapacity(c!.Value))
            .WithMessage($"Capacity must be between 1 and {IntakePolicy.MaxCapacity}.")
            .OverridePropertyName("Capacity");
    }
}

public class IntakeCreateRequestValidator : AbstractValidator<IntakeCreateRequest>
{
    public IntakeCreateRequestValidator()
    {
        RuleFor(x => x.ProgramId).NotNull().WithMessage("Program is required.");
        IntakeRules.Apply(this, x => x.AcademicYear, x => x.StartDate, x => x.ApplicationDeadline, x => x.Capacity);
    }
}

public class IntakeUpdateRequestValidator : AbstractValidator<IntakeUpdateRequest>
{
    public IntakeUpdateRequestValidator() =>
        IntakeRules.Apply(this, x => x.AcademicYear, x => x.StartDate, x => x.ApplicationDeadline, x => x.Capacity);
}
