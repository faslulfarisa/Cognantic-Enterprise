using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Auth;

public class RegisterRequest : IRequest<Result<RegisterResponse>>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // 'patient' or 'therapist'
}