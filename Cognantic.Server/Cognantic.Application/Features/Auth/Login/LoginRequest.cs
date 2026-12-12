using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Auth;

public class LoginRequest : IRequest<Result<LoginResponse>>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}