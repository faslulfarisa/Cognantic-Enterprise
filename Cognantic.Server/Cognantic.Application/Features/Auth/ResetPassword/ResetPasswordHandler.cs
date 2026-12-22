using Cognantic.Application.Common;
using MediatR;

namespace Cognantic.Application.Features.Auth;

public class ResetPasswordRequest
    : IRequest<Result<ResetPasswordResponse>>
{
    public string Email { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}

public class ResetPasswordResponse
{
    public string Message { get; set; } = string.Empty;
}

public class ResetPasswordHandler
    : IRequestHandler<ResetPasswordRequest,
        Result<ResetPasswordResponse>>
{
    // Legacy password reset is retired in P01
    public Task<Result<ResetPasswordResponse>> Handle(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<ResetPasswordResponse>.Failure(
                "Password reset could not be completed."));
    }
}