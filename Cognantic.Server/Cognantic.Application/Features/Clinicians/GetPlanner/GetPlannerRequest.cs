using MediatR;
using Cognantic.Application.Common;
using Cognantic.Application.Features.Clinicians.GetPlanner;

namespace Cognantic.Application.Features.Clinicians.GetPlanner;

public class GetPlannerRequest : IRequest<Result<GetPlannerResponse>>
{
    public Guid ClinicianId { get; set; }
}