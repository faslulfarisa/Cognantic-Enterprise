using FluentValidation;

namespace Cognantic.Application.Features.Clinicians.GetAvailableSlots;

public class GetAvailableSlotsValidator : AbstractValidator<GetAvailableSlotRequest>
{
    public GetAvailableSlotsValidator()
    {
        RuleFor(x => x.ClinicianId)
            .NotEmpty()
            .NotEqual(Guid.Empty)
            .WithMessage("Please select a valid clinician.");

        RuleFor(x => x.Date)
            .NotEmpty()
            .Must(date => date.Date >= DateTime.UtcNow.Date)
            .WithMessage("Cannot check available slots for a past date.");
    }
}