using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Patients.GetDashboard;

public class GetDashboardHandler
    : IRequestHandler<GetDashboardRequest, Result<GetDashboardResponse>>
{
    private readonly ICognanticDbContext _context;

    public GetDashboardHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<GetDashboardResponse>> Handle(
        GetDashboardRequest request, CancellationToken cancellationToken)
    {
        var patient = await _context.Patients
            .Include(p => p.User)
            .Include(p => p.Sessions)
                .ThenInclude(s => s.Clinician)
            .Include(p => p.Matches)
                .ThenInclude(m => m.Clinician)
            .FirstOrDefaultAsync(p => p.UserId == request.UserId, cancellationToken);

        if (patient == null)
            return Result<GetDashboardResponse>.Failure("Patient profile not found.");

        var displayName = !string.IsNullOrWhiteSpace(patient.User.FullName)
            ? patient.User.FullName
            : $"{patient.User.FirstName} {patient.User.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = patient.User.Email;

        var now = DateTime.UtcNow;

        // ── Split sessions into upcoming vs past ──────────────────
        // FIXED: include date check so expired "Scheduled" sessions
        // move to past automatically when their time passes.
        var upcomingSessions = patient.Sessions
            .Where(s => s.SessionDate > now && s.Status != "Cancelled")
            .OrderBy(s => s.SessionDate)
            .ToList();

        var pastSessions = patient.Sessions
            .Where(s => s.SessionDate <= now || s.Status == "Completed" || s.Status == "Cancelled")
            .OrderByDescending(s => s.SessionDate)
            .Take(5)
            .ToList();

        // ── ActiveClinician from the NEXT upcoming session ────────
        var nextSession = upcomingSessions.FirstOrDefault();

        ActiveClinicianDto? activeClinician = null;

        if (nextSession?.Clinician != null)
        {
            activeClinician = new ActiveClinicianDto
            {
                ClinicianId = nextSession.Clinician.Id,
                ClinicianName = nextSession.Clinician.Name,
                Specialty = nextSession.Clinician.Specialty,
                AvatarUrl = string.IsNullOrEmpty(nextSession.Clinician.AvatarUrl)
                                    ? "/images/default-avatar.png"
                                    : nextSession.Clinician.AvatarUrl,
                SessionType = nextSession.SessionType,
                NextSessionDate = nextSession.SessionDate,
            };
        }
        else
        {
            // No upcoming session — show most recently booked clinician
            // so the card never goes blank after a session expires
            var lastSession = pastSessions.FirstOrDefault(s => s.Clinician != null);
            if (lastSession?.Clinician != null)
            {
                activeClinician = new ActiveClinicianDto
                {
                    ClinicianId = lastSession.Clinician.Id,
                    ClinicianName = lastSession.Clinician.Name,
                    Specialty = lastSession.Clinician.Specialty,
                    AvatarUrl = string.IsNullOrEmpty(lastSession.Clinician.AvatarUrl)
                                        ? "/images/default-avatar.png"
                                        : lastSession.Clinician.AvatarUrl,
                    SessionType = lastSession.SessionType,
                    NextSessionDate = null,   // no upcoming — will show specialty instead
                };
            }
            else
            {
                // Truly no sessions — fall back to top match
                var topMatch = patient.Matches
                    .Where(m => m.IsActive)
                    .OrderByDescending(m => m.MatchScore)
                    .FirstOrDefault();

                if (topMatch?.Clinician != null)
                {
                    activeClinician = new ActiveClinicianDto
                    {
                        ClinicianId = topMatch.Clinician.Id,
                        ClinicianName = topMatch.Clinician.Name,
                        Specialty = topMatch.Clinician.Specialty,
                        AvatarUrl = string.IsNullOrEmpty(topMatch.Clinician.AvatarUrl)
                                            ? "/images/default-avatar.png"
                                            : topMatch.Clinician.AvatarUrl,
                        SessionType = "Matched",
                        NextSessionDate = null,
                    };
                }
            }
        }

        var response = new GetDashboardResponse
        {
            FullName = displayName,
            MRNo = patient.MRNo ?? string.Empty,
            CurrentStep = patient.CurrentStep ?? "Step 1 of 12",
            ResilienceScore = patient.ResilienceScore,
            ActiveClinician = activeClinician,

            UpcomingSessions = upcomingSessions
                .Select(s => new SessionSummaryDto
                {
                    SessionId = s.Id,
                    ClinicianName = s.Clinician?.Name ?? "—",
                    SessionType = s.SessionType,
                    SessionDate = s.SessionDate,
                    Status = s.Status,
                })
                .ToList(),

            PastSessions = pastSessions
                .Select(s => new SessionSummaryDto
                {
                    SessionId = s.Id,
                    ClinicianName = s.Clinician?.Name ?? "—",
                    SessionType = s.SessionType,
                    SessionDate = s.SessionDate,
                    Status = s.Status,
                })
                .ToList(),

            RecentMatches = patient.Matches
                .Where(m => m.IsActive)
                .OrderByDescending(m => m.MatchScore)
                .Take(3)
                .Select(m => new DashboardMatchDto
                {
                    ClinicianId = m.ClinicianId,
                    ClinicianName = m.Clinician.Name,
                    Specialty = m.Clinician.Specialty,
                    MatchScore = m.MatchScore,
                    AvatarUrl = string.IsNullOrEmpty(m.Clinician.AvatarUrl)
                                        ? "/images/default-avatar.png"
                                        : m.Clinician.AvatarUrl,
                })
                .ToList(),
        };

        return Result<GetDashboardResponse>.Success(response);
    }
}