using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Auth;

public class ResetPasswordRequest : IRequest<Result<ResetPasswordResponse>>
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class ResetPasswordResponse
{
    public string Message { get; set; } = "Password reset successfully. Please log in.";
}

public class ResetPasswordHandler
    : IRequestHandler<ResetPasswordRequest, Result<ResetPasswordResponse>>
{
    private readonly ICognanticDbContext _context;

    public ResetPasswordHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<ResetPasswordResponse>> Handle(
        ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive, cancellationToken);

        if (user == null)
            return Result<ResetPasswordResponse>.Failure("Invalid or expired reset code.");

        // Validate OTP
        if (string.IsNullOrEmpty(user.ResetToken) || user.ResetToken != request.Token)
            return Result<ResetPasswordResponse>.Failure("Incorrect reset code. Please try again.");

        // Check expiry
        if (user.ResetTokenExpiry == null || user.ResetTokenExpiry < DateTime.UtcNow)
            return Result<ResetPasswordResponse>.Failure("Reset code has expired. Please request a new one.");

        // Update password
        // Phase 2: user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.PasswordHash = request.NewPassword;   // plain for demo (matches LoginHandler check)
        user.ResetToken = null;
        user.ResetTokenExpiry = null;

        await _context.SaveChangesAsync(cancellationToken);

        return Result<ResetPasswordResponse>.Success(new ResetPasswordResponse
        {
            Message = "Password reset successfully. Please log in.",
        });
    }
}