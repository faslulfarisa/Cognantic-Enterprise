using FluentValidation;

namespace Cognantic.Application.Features.Patients.GetDashboard;

public class GetDashboardValidator : AbstractValidator<GetDashboardRequest>
{
    public GetDashboardValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .NotEqual(Guid.Empty)
            .WithMessage("A valid User ID is required to load the dashboard.");
    }
}