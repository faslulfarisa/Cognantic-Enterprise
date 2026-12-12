using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Admin.GetVettingList;

public class VettingListRequest : IRequest<Result<List<VettingListResponse>>>
{
    // Optionally add filter for 'All' vs 'Pending Only'
    public bool PendingOnly { get; set; } = true;
}