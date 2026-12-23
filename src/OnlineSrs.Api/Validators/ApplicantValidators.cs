using FluentValidation;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Validators;

public class ProfileRequestValidator : AbstractValidator<ProfileRequest>
{
    public ProfileRequestValidator(TimeProvider clock)
    {
        RuleFor(x => x.DateOfBirth).NotNull().WithMessage("Date of birth is required.")
            .Must(d => d!.Value <= IntakeAvailability.TodayUtc(clock)).When(x => x.DateOfBirth.HasValue, ApplyConditionTo.CurrentValidator)
            .WithMessage("Date of birth cannot be in the future.")
            .Must(d => d!.Value.Year >= 1900).When(x => x.DateOfBirth.HasValue, ApplyConditionTo.CurrentValidator)
            .WithMessage("Date of birth is not valid.");
        RuleFor(x => x.Gender).NotEmpty().WithMessage("Gender is required.")
            .Must(g => ProfileRules.NormalizeGender(g) is not null).When(x => !string.IsNullOrWhiteSpace(x.Gender), ApplyConditionTo.CurrentValidator)
            .WithMessage("Gender must be Male or Female.");
        RuleFor(x => x.Phone).NotEmpty().WithMessage("Phone is required.")
            .MaximumLength(20).WithMessage("Phone must be at most 20 characters.");
        RuleFor(x => x.ZoneId).NotNull().WithMessage("Zone is required.");
        RuleFor(x => x.PreviousSchool).NotEmpty().WithMessage("Previous school is required.")
            .MaximumLength(150).WithMessage("Previous school must be at most 150 characters.");
        RuleFor(x => x.GraduationYear).NotNull().WithMessage("Graduation year is required.")
            .InclusiveBetween(ProfileRules.MinGraduationYear, ProfileRules.MaxGraduationYear)
            .WithMessage($"Graduation year must be between {ProfileRules.MinGraduationYear} and {ProfileRules.MaxGraduationYear}.");
        RuleFor(x => x.Grade12Result).NotNull().WithMessage("Grade 12 result is required.")
            .InclusiveBetween(ProfileRules.MinGrade12Result, ProfileRules.MaxGrade12Result)
            .WithMessage($"Grade 12 result must be between {ProfileRules.MinGrade12Result} and {ProfileRules.MaxGrade12Result}.")
            .PrecisionScale(5, 2, false).WithMessage("Grade 12 result can have at most 2 decimal places.");
    }
}

public class StartApplicationRequestValidator : AbstractValidator<StartApplicationRequest>
{
    public StartApplicationRequestValidator() =>
        RuleFor(x => x.IntakeId).NotNull().WithMessage("Intake is required.");
}
