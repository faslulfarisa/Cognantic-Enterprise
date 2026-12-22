using Cognantic.Application.Common;
using MediatR;

namespace Cognantic.Application.Features.Auth;

public class ForgotPasswordRequest
    : IRequest<Result<ForgotPasswordResponse>>
{
    public string Email { get; set; } = string.Empty;
}

public class ForgotPasswordResponse
{
    public string Message { get; set; } = string.Empty;
}

public class ForgotPasswordHandler
    : IRequestHandler<ForgotPasswordRequest,
        Result<ForgotPasswordResponse>>
{
    // Legacy recovery is retired in P01
    public Task<Result<ForgotPasswordResponse>> Handle(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<ForgotPasswordResponse>.Failure(
                "Legacy password recovery is unavailable."));
    }
}