using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Auth;

public class Auth_RegisterHandler
    : IRequestHandler<RegisterRequest, Result<RegisterResponse>>
{
    // Legacy registration is retired in P01
    public Task<Result<RegisterResponse>> Handle(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<RegisterResponse>.Failure(
                "Legacy registration is unavailable."));
    }
}