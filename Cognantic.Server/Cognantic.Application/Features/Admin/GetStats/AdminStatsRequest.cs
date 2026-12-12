using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Admin.GetStats;

public class GetAdminStatsRequest : IRequest<Result<AdminStatsResponse>>
{
    // Usually empty, or could include a DateRange filter
}