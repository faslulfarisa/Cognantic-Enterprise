using FluentValidation;

namespace Cognantic.Application.Features.Admin.VettingAction;

public class VettingActionValidator : AbstractValidator<VettingActionRequest>
{
    public VettingActionValidator()
    {
        RuleFor(x => x.ClinicianId).NotEmpty();

        // If rejecting, require a reason/remark
        RuleFor(x => x.Remarks)
            .NotEmpty()
            .When(x => !x.Approve)
            .WithMessage("A remark is required when rejecting a clinician.");
    }
}