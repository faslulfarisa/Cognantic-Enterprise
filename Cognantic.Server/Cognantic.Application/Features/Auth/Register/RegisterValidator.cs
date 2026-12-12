using FluentValidation;

namespace Cognantic.Application.Features.Auth;

public class RegisterValidator : AbstractValidator<RegisterRequest>
{
    public RegisterValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
               RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => r.ToLower() == "patient" || r.ToLower() == "therapist")
            .WithMessage("Role must be 'patient' or 'therapist'.");
    }
}