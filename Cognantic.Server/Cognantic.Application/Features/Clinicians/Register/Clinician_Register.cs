using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Clinicians.Register;

// ── Request ───────────────────────────────────────────────────────
public class Clinician_RegisterRequest : IRequest<Result<Clinician_RegisterResponse>>
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Credential { get; set; } = string.Empty;
    public string ExperienceInYears { get; set; } = string.Empty;
    public decimal HourlyRate { get; set; }
    public string? Bio { get; set; }
    public string? DocumentsUrl { get; set; }
}

// ── Response ──────────────────────────────────────────────────────
public class Clinician_RegisterResponse
{
    public Guid ClinicianId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

// ── Handler ───────────────────────────────────────────────────────
public class Clinician_RegisterHandler
    : IRequestHandler<Clinician_RegisterRequest, Result<Clinician_RegisterResponse>>
{
    private readonly ICognanticDbContext _context;

    public Clinician_RegisterHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<Clinician_RegisterResponse>> Handle(
        Clinician_RegisterRequest request, CancellationToken ct)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<Clinician_RegisterResponse>.Failure("Name is required.");
        if (string.IsNullOrWhiteSpace(request.RegistrationNumber))
            return Result<Clinician_RegisterResponse>.Failure("Registration number is required.");
        if (string.IsNullOrWhiteSpace(request.Specialty))
            return Result<Clinician_RegisterResponse>.Failure("Specialty is required.");
        if (request.HourlyRate <= 0)
            return Result<Clinician_RegisterResponse>.Failure("Hourly rate must be greater than zero.");

        // Ensure the user exists
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, ct);
        if (user is null)
            return Result<Clinician_RegisterResponse>.Failure("User not found.");

        // Prevent duplicate registrations
        var existing = await _context.Clinician
            .FirstOrDefaultAsync(c => c.UserId == request.UserId, ct);
        if (existing is not null)
            return Result<Clinician_RegisterResponse>.Failure(
                $"A clinician profile already exists for this account (status: {existing.VettingStatus}).");

        var clinician = new Clinician
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Name = request.Name.Trim(),
            Email = user.Email ?? string.Empty,
            Specialty = request.Specialty.Trim(),
            Credential = request.Credential.Trim(),
            ExperienceInYears = request.ExperienceInYears.Trim(),
            HourlyRate = request.HourlyRate,
            AvatarUrl = request.DocumentsUrl,   // store docs URL in AvatarUrl until dedicated field added
            VettingStatus = "Pending",
        };

        _context.Clinician.Add(clinician);
        await _context.SaveChangesAsync(ct);

        return Result<Clinician_RegisterResponse>.Success(new Clinician_RegisterResponse
        {
            ClinicianId = clinician.Id,
            Status = "Pending",
            Message = "Registration submitted. Awaiting admin approval.",
        });
    }
}