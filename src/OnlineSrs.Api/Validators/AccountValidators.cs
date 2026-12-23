using FluentValidation;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Validators;

internal static class AccountRules
{
    public static IRuleBuilderOptions<T, string?> ValidEmail<T>(this IRuleBuilder<T, string?> rule) => rule
        .NotEmpty().WithMessage("Email is required.")
        .MaximumLength(150).WithMessage("Email must be at most 150 characters.")
        .EmailAddress().WithMessage("Email is not a valid email address.");

    public static IRuleBuilderOptions<T, string?> ValidPassword<T>(this IRuleBuilder<T, string?> rule) => rule
        .Must(PasswordPolicy.IsValid)
        .WithMessage((_, password) => PasswordPolicy.Validate(password) ?? "Password is not valid.");

    public static IRuleBuilderOptions<T, string?> ValidFullName<T>(this IRuleBuilder<T, string?> rule) => rule
        .NotEmpty().WithMessage("Full name is required.")
        .MaximumLength(100).WithMessage("Full name must be at most 100 characters.");
}

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.NationalId)
            .NotEmpty().WithMessage("National ID is required.")
            .MaximumLength(30).WithMessage("National ID must be at most 30 characters.");
        RuleFor(x => x.Password).ValidPassword();
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email is required.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required.");
    }
}

public class CreateRegistrarRequestValidator : AbstractValidator<CreateRegistrarRequest>
{
    public CreateRegistrarRequestValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).ValidPassword();
    }
}
