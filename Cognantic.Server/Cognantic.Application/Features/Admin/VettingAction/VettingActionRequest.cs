using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Admin.VettingAction;

public class VettingActionRequest : IRequest<Result<VettingActionResponse>>
{
    public Guid ClinicianId { get; set; }
    public bool Approve { get; set; } // True to Activate, False to Reject
    public string? Remarks { get; set; }
}
