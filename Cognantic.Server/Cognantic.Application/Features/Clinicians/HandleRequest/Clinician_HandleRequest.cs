using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Clinicians.HandleRequest;

// ── Request ───────────────────────────────────────────────────────
public class Clinician_HandleRequestRequest : IRequest<Result<Clinician_HandleRequestResponse>>
{
    public Guid RequestId { get; set; }   // Match.Id
    public string Action { get; set; } = string.Empty;   // "accept" | "decline"
}

// ── Response ──────────────────────────────────────────────────────
public class Clinician_HandleRequestResponse
{
    public Guid RequestId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ProcessedAt { get; set; } = string.Empty;
}

// ── Handler ───────────────────────────────────────────────────────
public class Clinician_HandleRequestHandler
    : IRequestHandler<Clinician_HandleRequestRequest, Result<Clinician_HandleRequestResponse>>
{
    private readonly ICognanticDbContext _context;

    public Clinician_HandleRequestHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<Clinician_HandleRequestResponse>> Handle(
        Clinician_HandleRequestRequest request, CancellationToken ct)
    {
        if (request.Action != "accept" && request.Action != "decline")
            return Result<Clinician_HandleRequestResponse>.Failure(
                "Action must be 'accept' or 'decline'.");

        var match = await _context.Match
            .FirstOrDefaultAsync(m => m.Id == request.RequestId, ct);

        if (match is null)
            return Result<Clinician_HandleRequestResponse>.Failure("Request not found.");

        if (match.Status != "Pending")
            return Result<Clinician_HandleRequestResponse>.Failure(
                $"Cannot act on a request with status '{match.Status}'.");

        var now = DateTime.UtcNow;

        match.Status = request.Action == "accept" ? "Accepted" : "Declined";
        match.UpdatedTime = now;

        // If declined, flag for admin reassignment by appending a note
        // (a real implementation would trigger a notification/event here)

        await _context.SaveChangesAsync(ct);

        return Result<Clinician_HandleRequestResponse>.Success(new Clinician_HandleRequestResponse
        {
            RequestId = match.Id,
            Status = match.Status,
            ProcessedAt = now.ToString("o"),
        });
    }
}