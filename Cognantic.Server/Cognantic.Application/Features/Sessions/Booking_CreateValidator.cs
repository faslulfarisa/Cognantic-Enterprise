using FluentValidation;

namespace Cognantic.Application.Features.Sessions;

public class Booking_CreateValidator : AbstractValidator<Booking_CreateRequest>
{
    public Booking_CreateValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.ClinicianId).NotEmpty();
        RuleFor(x => x.SessionDate)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("You cannot book a session in the past.");
    }
}