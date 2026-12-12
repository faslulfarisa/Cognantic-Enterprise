using FluentValidation;

namespace Cognantic.Application.Features.Admin.GetVettingList;

public class GetVettingListValidator : AbstractValidator<VettingListRequest>
{
    public GetVettingListValidator()
    {
        // Typically, a boolean filter doesn't need much validation, 
        // but we keep the file for architectural consistency.
        RuleFor(x => x.PendingOnly)
            .NotNull();
    }
}