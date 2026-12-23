using FluentValidation;
using OnlineSrs.Api.Dtos;

namespace OnlineSrs.Api.Validators;

public class VerifyDocumentRequestValidator : AbstractValidator<VerifyDocumentRequest>
{
    public VerifyDocumentRequestValidator()
    {
        RuleFor(x => x.Status).NotEmpty().WithMessage("Status is required.")
            .Must(s => s is "Verified" or "Not Valid").When(x => !string.IsNullOrEmpty(x.Status), ApplyConditionTo.CurrentValidator)
            .WithMessage("Status must be Verified or Not Valid.");
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Note must be at most 300 characters.");
    }
}
