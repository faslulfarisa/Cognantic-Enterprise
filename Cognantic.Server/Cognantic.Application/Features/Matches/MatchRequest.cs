using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Matches;

public class MatchRequest : IRequest<Result<List<MatchResponse>>>
{
    public Guid PatientId { get; set; }
}

