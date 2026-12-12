// Cognantic.Application/Features/Clinicians/GetPatientRequests/Clinician_GetPatientRequests.cs
// GET /api/v1/Clinician/{clinicianId}/patient-requests
// Returns patient assignment requests routed to this clinician by Admin.
// These originate from Match records where the clinician has been assigned
// but not yet accepted/declined the assignment.

using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Clinicians.GetPatientRequests;

// ── Response ──────────────────────────────────────────────────────
public class ClinicianPatientRequestDto
{
    public Guid RequestId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientEmail { get; set; } = string.Empty;
    public string Narrative { get; set; } = string.Empty;
    public string RequestedAt { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;   // Pending | Accepted | Declined
}

// ── Request ───────────────────────────────────────────────────────
public class Clinician_GetPatientRequestsRequest
    : IRequest<Result<List<ClinicianPatientRequestDto>>>
{
    public Guid ClinicianId { get; set; }
}

// ── Handler ───────────────────────────────────────────────────────
public class Clinician_GetPatientRequestsHandler
    : IRequestHandler<Clinician_GetPatientRequestsRequest, Result<List<ClinicianPatientRequestDto>>>
{
    private readonly ICognanticDbContext _context;

    public Clinician_GetPatientRequestsHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<List<ClinicianPatientRequestDto>>> Handle(
        Clinician_GetPatientRequestsRequest request, CancellationToken ct)
    {
        // Resolve clinician by UserId or by Clinician.Id
        var clinician = await _context.Clinician
            .FirstOrDefaultAsync(c => c.Id == request.ClinicianId || c.UserId == request.ClinicianId, ct);

        if (clinician is null)
            return Result<List<ClinicianPatientRequestDto>>.Failure("Clinician not found.");

        // Fetch matches assigned to this clinician that are pending clinician response
        var matches = await _context.Match
            .Include(m => m.Patient)
            .Where(m => m.ClinicianId == clinician.Id &&
                        (m.Status == "Pending" || m.Status == "Accepted" || m.Status == "Declined"))
            .OrderByDescending(m => m.CreatedTime)
            .ToListAsync(ct);

        var result = matches.Select(m => new ClinicianPatientRequestDto
        {
            RequestId = m.Id,
            PatientId = m.PatientId,
            PatientName = m.Patient?.Name ?? "Unknown",
            PatientEmail = m.Patient?.Email ?? string.Empty,
            Narrative = m.Patient?.Narrative ?? string.Empty,
            RequestedAt = m.CreatedTime.ToString("o"),
            Status = m.Status,
        }).ToList();

        return Result<List<ClinicianPatientRequestDto>>.Success(result);
    }
}