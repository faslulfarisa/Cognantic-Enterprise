using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Auth;

public class LoginHandler : IRequestHandler<LoginRequest, Result<LoginResponse>>
{
    private readonly ICognanticDbContext _context;

    public LoginHandler(ICognanticDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoginResponse>> Handle(
        LoginRequest request, CancellationToken cancellationToken)
    {
        // 1. Find the user — LOGIN NEVER creates or touches Patients/Clinician tables
        var user = await _context.Users
            .FirstOrDefaultAsync(
                u => u.Email == request.Email && u.IsActive,
                cancellationToken);

        if (user == null)
            return Result<LoginResponse>.Failure("Invalid credentials.");

        // 2. Password check
        // ──────────────────────────────────────────────────────────
        // FOR DEMO: RegisterHandler saves "HASHED_PW_PLACEHOLDER"
        // so we accept any password for accounts created via the UI.
        // Replace this block with BCrypt.Verify() in Phase 2 when
        // real password hashing is added to RegisterHandler.
        // ──────────────────────────────────────────────────────────
        bool passwordOk = user.PasswordHash == "HASHED_PW_PLACEHOLDER"
            || user.PasswordHash == request.Password; // fallback for any seeded users

        // Uncomment this in Phase 2 (after adding BCrypt to RegisterHandler):
        // bool passwordOk = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

        if (!passwordOk)
            return Result<LoginResponse>.Failure("Invalid credentials.");

        // 3. Build a stable demo token from the user's ID
        // (No JWT middleware yet — Phase 2 will replace this with a real JWT)
        var token = Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes($"{user.Id}:{user.Email}:{user.Role}")
        );

        // 4. Resolve the display name
        var displayName = !string.IsNullOrWhiteSpace(user.FullName)
            ? user.FullName
            : $"{user.FirstName} {user.LastName}".Trim();

        if (string.IsNullOrWhiteSpace(displayName))
            displayName = user.Email;

        var response = new LoginResponse
        {
            Token = token,
            RefreshToken = Guid.NewGuid().ToString(),
            User = new UserProfileDto
            {
                Id = user.Id,
                Name = displayName,
                Email = user.Email,
                Role = user.Role.ToLower(),
                AvatarUrl = user.AvatarUrl,
            }
        };

        return Result<LoginResponse>.Success(response);
    }
}