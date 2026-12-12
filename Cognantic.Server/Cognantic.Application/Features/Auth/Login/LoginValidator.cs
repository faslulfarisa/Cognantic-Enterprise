using FluentValidation;

namespace Cognantic.Application.Features.Auth;

public class Auth_LoginValidator : AbstractValidator<LoginRequest>
{
    public Auth_LoginValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}