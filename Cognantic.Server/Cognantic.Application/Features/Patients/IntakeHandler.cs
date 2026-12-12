using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Patients;

public class IntakeHandler : IRequestHandler<IntakeRequest, Result<IntakeResponse>>
{
    private readonly ICognanticDbContext _context;

    public IntakeHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<IntakeResponse>> Handle(
        IntakeRequest request, CancellationToken cancellationToken)
    {
        // ── THE FIX ───────────────────────────────────────────────────────────
        // RegisterHandler already created a Patient row when the user signed up.
        // Intake must UPDATE that existing row — never INSERT a new one.
        // The old code was trying to INSERT, causing the duplicate UserId crash.
        // ─────────────────────────────────────────────────────────────────────

        // 1. Find the Patient record that RegisterHandler created (lookup by UserId)
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.UserId == request.Id, cancellationToken);

        if (patient == null)
            return Result<IntakeResponse>.Failure(
                "Patient profile not found. Please ensure registration completed successfully.");

        // 2. Update ALL intake fields — Step 1 (profile) + Step 2 (narrative)
        patient.Language = request.Language;
        patient.AgeGroup = request.AgeGroup;
        patient.Location = request.Location;
        patient.SessionMode = request.SessionMode;
        patient.Narrative = request.Narrative;
        patient.ResilienceScore = request.InitialResilienceScore;
        patient.CurrentStep = "Step 1 of 12";

        // Generate MRNo only if not already assigned
        if (string.IsNullOrWhiteSpace(patient.MRNo))
        {
            patient.MRNo = $"MR-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}";
        }

        // 3. Save — EF tracks the existing entity so this is an UPDATE
        await _context.SaveChangesAsync(cancellationToken);

        return Result<IntakeResponse>.Success(new IntakeResponse
        {
            PatientId = patient.Id,
            MRNo = patient.MRNo,
            Status = "Active",
            SubmittedAt = DateTime.UtcNow,
        });
    }
}