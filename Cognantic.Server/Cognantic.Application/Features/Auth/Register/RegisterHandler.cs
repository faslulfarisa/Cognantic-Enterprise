using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;

namespace Cognantic.Application.Features.Auth;

public class Auth_RegisterHandler : IRequestHandler<RegisterRequest, Result<RegisterResponse>>
{
    private readonly ICognanticDbContext _context;

    public Auth_RegisterHandler(ICognanticDbContext context)
    {
        _context = context;
    }

    public async Task<Result<RegisterResponse>> Handle(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        // 1. Block duplicate emails
        var exists = await _context.Users
            .AnyAsync(u => u.Email == request.Email, cancellationToken);

        if (exists)
            return Result<RegisterResponse>.Failure("Email already registered.");

        // 2. Create the User identity record
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            FullName = request.FullName,
            Role = request.Role.ToLower(),
            PasswordHash = "HASHED_PW_PLACEHOLDER", // Phase 2: replace with BCrypt hash
            IsActive = true,
            CreatedTime = DateTime.UtcNow,
            CreatedBy = "System_Registration",
        };

        _context.Users.Add(user);

        // 3. Role-specific profile — guarded with AnyAsync to prevent duplicate key
        //    on any retry or race condition
        if (user.Role == "patient")
        {
            var patientExists = await _context.Patients
                .AnyAsync(p => p.UserId == user.Id, cancellationToken);

            if (!patientExists)
            {
                _context.Patients.Add(new Domain.Entities.Patient
                {
                    UserId = user.Id,
                    Email = user.Email,
                    MRNo = $"PAT-{DateTime.Now.Year}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
                    CurrentStep = "1",
                    ResilienceScore = 0,
                    IsActive = true,
                    CreatedTime = DateTime.UtcNow,
                    CreatedBy = "System_Registration",
                });
            }
        }
        else if (user.Role is "therapist" or "clinician")
        {
            var clinicianExists = await _context.Clinician
                .AnyAsync(c => c.UserId == user.Id, cancellationToken);

            if (!clinicianExists)
            {
                _context.Clinician.Add(new Clinician
                {
                    UserId = user.Id,
                    Name = user.FullName,
                    Email = user.Email,
                    Specialty = "General",
                    ExperienceInYears = "0",
                    VettingStatus = "Pending",
                    IsActive = true,
                    CreatedTime = DateTime.UtcNow,
                    CreatedBy = "System_Registration",
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result<RegisterResponse>.Success(new RegisterResponse
        {
            Id = user.Id,
            Message = "Registration successful. Please log in.",
        });
    }
}