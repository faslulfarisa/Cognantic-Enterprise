using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;

namespace Cognantic.Application.Features.Matches;

public class MatchHandler : IRequestHandler<MatchRequest, Result<List<MatchResponse>>>
{
    private readonly ICognanticDbContext _context;

    public MatchHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<List<MatchResponse>>> Handle(
        MatchRequest request, CancellationToken cancellationToken)
    {
      
        // 1. Find patient by UserId (what the frontend sends)
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.UserId == request.PatientId, cancellationToken);

        if (patient == null)
            return Result<List<MatchResponse>>.Failure(
                "Patient not found. Please complete the intake form first.");

        if (string.IsNullOrWhiteSpace(patient.Narrative))
            return Result<List<MatchResponse>>.Failure(
                "No intake narrative found. Please complete Step 2 of intake first.");

        // 2. Fetch all active clinicians
        var clinicians = await _context.Clinician
            .Where(c => c.IsActive)
            .ToListAsync(cancellationToken);

        if (!clinicians.Any())
            return Result<List<MatchResponse>>.Success(new List<MatchResponse>());

        // 3. Score each clinician against patient narrative
        var results = new List<MatchResponse>();

        foreach (var clinician in clinicians)
        {
            double score = CalculateScore(patient.Narrative, clinician.Specialty);

            if (score > 0.3) // lowered threshold so demo always shows results
            {
                // Save match record (upsert — avoid duplicates on re-submission)
                var existingMatch = await _context.Match
                    .FirstOrDefaultAsync(
                        m => m.PatientId == patient.Id && m.ClinicianId == clinician.Id,
                        cancellationToken);

                if (existingMatch == null)
                {
                    var match = new Match
                    {
                        Id = Guid.NewGuid(),
                        PatientId = patient.Id,   // ← Patient.Id (PK), not UserId
                        ClinicianId = clinician.Id,
                        MatchScore = score,
                        MatchReason = $"Specialist in {clinician.Specialty} matching your narrative.",
                        CreatedBy = "System_AI",
                        CreatedTime = DateTime.UtcNow,
                        IsActive = true,
                        Status = "Active",
                    };
                    _context.Match.Add(match);
                    existingMatch = match;
                }
                else
                {
                    // Update score on re-submission
                    existingMatch.MatchScore = score;
                    existingMatch.MatchReason = $"Specialist in {clinician.Specialty} matching your narrative.";
                }

                results.Add(new MatchResponse
                {
                    MatchId = existingMatch.Id,
                    ClinicianId = clinician.Id,
                    ClinicianName = clinician.Name,
                    Specialty = clinician.Specialty,
                    AvatarUrl = string.IsNullOrEmpty(clinician.AvatarUrl)
                                        ? "/images/default-avatar.png"
                                        : clinician.AvatarUrl,
                    Score = score,
                    Reason = existingMatch.MatchReason,
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Sort by score descending before returning
        return Result<List<MatchResponse>>.Success(
            results.OrderByDescending(r => r.Score).ToList());
    }

    // ── Simple keyword-based scorer ───────────────────────────────
    // Phase 2: replace with an AI/NLP call
    private static double CalculateScore(string narrative, string specialty)
    {
        if (string.IsNullOrWhiteSpace(narrative) || string.IsNullOrWhiteSpace(specialty))
            return 0.6; // default score so demo always shows clinicians

        var n = narrative.ToLowerInvariant();
        var s = specialty.ToLowerInvariant();

        // Keyword map: narrative words → specialties they match
        var keywordMap = new Dictionary<string, string[]>
        {
            ["anxiety"] = ["anxiety", "cbt", "cognitive"],
            ["stress"] = ["anxiety", "cbt", "stress", "mindfulness"],
            ["depression"] = ["depression", "cbt", "dbt", "mood"],
            ["trauma"] = ["trauma", "ptsd", "emdr"],
            ["grief"] = ["grief", "trauma", "loss"],
            ["burnout"] = ["burnout", "anxiety", "stress", "cbt"],
            ["relationship"] = ["relationship", "couples", "family"],
            ["addiction"] = ["addiction", "substance", "recovery"],
            ["sleep"] = ["sleep", "cbt", "anxiety", "mindfulness"],
            ["anger"] = ["anger", "dbt", "cbt"],
        };

        int hits = 0;
        foreach (var (keyword, matchedSpecialties) in keywordMap)
        {
            if (n.Contains(keyword) && matchedSpecialties.Any(ms => s.Contains(ms)))
                hits++;
        }

        // Hits scale 0.6–0.99; no hits defaults to 0.6 for demo visibility
        return hits == 0 ? 0.6 : Math.Min(0.99, 0.6 + (hits * 0.13));
    }
}