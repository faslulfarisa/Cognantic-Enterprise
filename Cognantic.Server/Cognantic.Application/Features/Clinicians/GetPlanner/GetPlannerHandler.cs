using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Clinicians.GetPlanner;

public class GetPlannerHandler : IRequestHandler<GetPlannerRequest, Result<GetPlannerResponse>>
{
    private readonly ICognanticDbContext _context;

    public GetPlannerHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<GetPlannerResponse>> Handle(
        GetPlannerRequest request, CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;

        // ── THE FIX ───────────────────────────────────────────────────────────
        // Frontend sends user.id (UserId). Old code used c.Id == request.ClinicianId
        // which matched Clinician.Id (PK) — always "Clinician not found."
        // Fix: try UserId first, fall back to Clinician.Id for seeded demo data.
        // ─────────────────────────────────────────────────────────────────────
        var clinician = await _context.Clinician
            .Include(c => c.Sessions.Where(s => s.SessionDate.Date == today))
                .ThenInclude(s => s.Patient)
                    .ThenInclude(p => p.User)
            .Include(c => c.Matches.Where(m => !m.IsAccepted && m.IsActive))
                .ThenInclude(m => m.Patient)
                    .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(
                c => c.UserId == request.ClinicianId || c.Id == request.ClinicianId,
                cancellationToken);

        if (clinician == null)
            return Result<GetPlannerResponse>.Failure("Clinician not found.");

        // Helper: get display name from User entity
        static string GetDisplayName(Domain.Entities.User? user)
        {
            if (user == null) return "Unknown Patient";
            if (!string.IsNullOrWhiteSpace(user.FullName)) return user.FullName;
            var name = $"{user.FirstName} {user.LastName}".Trim();
            return string.IsNullOrWhiteSpace(name) ? user.Email : name;
        }

        var response = new GetPlannerResponse
        {
            ClinicianId = clinician.Id,
            ClinicianName = clinician.Name,
            Specialty = clinician.Specialty,
            TotalSessionsToday = clinician.Sessions.Count,
            PendingRequestCount = clinician.Matches.Count,

            TodaysSchedule = clinician.Sessions
                .OrderBy(s => s.SessionDate)
                .Select(s => new PlannerSessionDto
                {
                    SessionId = s.Id,
                    PatientName = GetDisplayName(s.Patient?.User),
                    Time = s.SessionDate,
                    SessionType = s.SessionType,
                    Status = s.Status,
                    Notes = s.Notes,
                })
                .ToList(),

            PendingMatches = clinician.Matches
                .OrderByDescending(m => m.MatchScore)
                .Select(m => new PendingMatchDto
                {
                    MatchId = m.Id,
                    PatientId = m.PatientId,
                    PatientName = GetDisplayName(m.Patient?.User),
                    PatientNarrativeSnippet = string.IsNullOrEmpty(m.Patient?.Narrative)
                        ? "No narrative provided."
                        : m.Patient.Narrative.Length > 120
                            ? m.Patient.Narrative[..120] + "…"
                            : m.Patient.Narrative,
                    MatchScore = m.MatchScore,
                    MatchReason = m.MatchReason,
                    RequestedSlot = m.CreatedTime.ToString("ddd, dd MMM • hh:mm tt"),
                })
                .ToList(),
        };

        return Result<GetPlannerResponse>.Success(response);
    }
}