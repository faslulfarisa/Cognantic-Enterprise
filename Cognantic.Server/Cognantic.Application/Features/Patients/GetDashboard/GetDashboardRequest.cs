using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Patients.GetDashboard;

public class GetDashboardRequest : IRequest<Result<GetDashboardResponse>>
{
    public Guid UserId { get; set; }
}