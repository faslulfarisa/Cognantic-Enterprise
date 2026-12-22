using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Auth;

public class LoginHandler
    : IRequestHandler<LoginRequest, Result<LoginResponse>>
{
    // Legacy authentication is retired in P01
    public Task<Result<LoginResponse>> Handle(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<LoginResponse>.Failure("Invalid credentials."));
    }
}