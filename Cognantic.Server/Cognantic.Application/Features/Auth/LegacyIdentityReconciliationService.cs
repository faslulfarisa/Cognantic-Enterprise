using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Auth;

public class LegacyIdentityReconciliationService
{
    private readonly ICognanticDbContext _context;

    public LegacyIdentityReconciliationService(
        ICognanticDbContext context)
    {
        _context = context;
    }

    public async Task<(int Pending, int NeedsReview, int Skipped)>
        ReconcileAsync(CancellationToken cancellationToken = default)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.Role,
                u.IsActive
            })
            .ToListAsync(cancellationToken);

        var patients = (await _context.Patients
            .AsNoTracking()
            .Select(p => new
            {
                p.Id,
                p.UserId,
                p.IsActive
            })
            .ToListAsync(cancellationToken))
            .ToLookup(p => p.UserId);

        var clinicians = (await _context.Clinician
            .AsNoTracking()
            .Select(c => new
            {
                c.Id,
                c.UserId,
                c.IsActive
            })
            .ToListAsync(cancellationToken))
            .ToLookup(c => c.UserId);

        var existingMappings = (await _context.LegacyIdentityMappings
            .Select(m => m.LegacyUserId)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var duplicateEmails = users
            .GroupBy(
                u => u.Email?.Trim() ?? string.Empty,
                StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int pending = 0;
        int needsReview = 0;
        int skipped = 0;

        var correlationId = Guid.NewGuid().ToString("N");

        foreach (var user in users)
        {
            if (existingMappings.Contains(user.Id))
            {
                skipped++;
                continue;
            }

            var patientProfiles = patients[user.Id].ToList();
            var clinicianProfiles = clinicians[user.Id].ToList();

            var role = user.Role?.Trim().ToLowerInvariant();

            bool validPatient =
                role == "patient" &&
                patientProfiles.Count == 1 &&
                patientProfiles[0].IsActive &&
                clinicianProfiles.Count == 0;

            bool validClinician =
                (role == "therapist" || role == "clinician") &&
                clinicianProfiles.Count == 1 &&
                clinicianProfiles[0].IsActive &&
                patientProfiles.Count == 0;

            bool requiresReview =
                !user.IsActive ||
                string.IsNullOrWhiteSpace(user.Email) ||
                duplicateEmails.Contains(user.Email.Trim()) ||
                (!validPatient && !validClinician);

            var mapping = new LegacyIdentityMapping
            {
                LegacyUserId = user.Id,

                LegacyPatientId = validPatient
                    ? patientProfiles[0].Id
                    : null,

                LegacyClinicianId = validClinician
                    ? clinicianProfiles[0].Id
                    : null,

                IdentityUserId = null,
                VerifiedAtUtc = null,

                Status = requiresReview
                    ? LegacyIdentityStatus.NeedsReview
                    : LegacyIdentityStatus.PendingVerification,

                CreatedBy = "System_LegacyReconciliation"
            };

            _context.LegacyIdentityMappings.Add(mapping);

            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    Action = "LegacyMappingCreated",
                    ResourceType = "LegacyIdentityMapping",
                    ResourceId = mapping.Id,
                    Outcome = AuditOutcome.Succeeded,
                    CorrelationId = correlationId
                });

            if (requiresReview)
                needsReview++;
            else
                pending++;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return (pending, needsReview, skipped);
    }
}