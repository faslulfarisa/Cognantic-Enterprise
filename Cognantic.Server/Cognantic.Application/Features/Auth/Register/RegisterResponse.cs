namespace Cognantic.Application.Features.Auth;

public class RegisterResponse
{
    public Guid Id { get; set; }
    public string Message { get; set; } = "Registration successful. Please complete your profile.";
}