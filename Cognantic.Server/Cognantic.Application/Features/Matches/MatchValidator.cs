using FluentValidation;

namespace Cognantic.Application.Features.Matches;

public class MatchValidator : AbstractValidator<MatchRequest>
{
    public MatchValidator()
    {
        // 1. PatientId must not be empty
        RuleFor(x => x.PatientId)
            .NotEmpty()
            .WithMessage("A valid Patient ID is required to perform matching.");

        // 2. Business Logic: Ensure the GUID isn't the default 0000...
        RuleFor(x => x.PatientId)
            .NotEqual(Guid.Empty)
            .WithMessage("The provided Patient ID is invalid.");
    }
}