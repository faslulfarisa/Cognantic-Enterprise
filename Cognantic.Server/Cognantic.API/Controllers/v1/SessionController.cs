using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Features.Sessions;
using Cognantic.Application.Features.Sessions.End;
using Cognantic.API.Services;
using Cognantic.Infrastructure.Persistence;

namespace Cognantic.API.Controllers.v1;
[NonController]
[ApiController]
[Route("api/v1/[controller]")]
public class SessionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly CognanticDbContext _context;
    private readonly ZoomService _zoom;

    public SessionsController(IMediator mediator, CognanticDbContext context, ZoomService zoom)
    {
        _mediator = mediator;
        _context = context;
        _zoom = zoom;
    }

    // ─────────────────────────────────────────────────────────────
    // POST /api/v1/Sessions/book
    // Creates a new session, holds escrow, and generates Zoom link
    // ─────────────────────────────────────────────────────────────
    [HttpPost("book")]
    public async Task<IActionResult> CreateBooking([FromBody] Booking_CreateRequest request)
    {
        // Generate Zoom link only if not provided by the client
        if (string.IsNullOrWhiteSpace(request.MeetLink))
        {
            try
            {
                request.MeetLink = await _zoom.CreateMeetingAsync(
                    "Cognantic Session",
                    request.SessionDate);
            }
            catch
            {
                // Non‑fatal – clinician can add the link manually later
            }
        }

        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    // ─────────────────────────────────────────────────────────────
    // GET /api/v1/Sessions/upcoming/{patientId}
    // Returns all upcoming scheduled sessions for a patient
    // ─────────────────────────────────────────────────────────────
    [HttpGet("upcoming/{patientId}")]
    public async Task<IActionResult> GetUpcoming(Guid patientId)
    {
        var sessions = await _context.Session
            .Include(s => s.Clinician)
            .Where(s => s.PatientId == patientId
                     && s.Status == "Scheduled"
                     && s.SessionDate >= DateTime.UtcNow
                     && s.IsActive)
            .OrderBy(s => s.SessionDate)
            .Select(s => new UpcomingSessionDto
            {
                SessionId = s.Id,
                SessionDate = s.SessionDate,
                SessionType = s.SessionType ?? "General Session",
                Status = s.Status,
                MeetLink = s.MeetLink,
                ConfirmationCode = s.ConfirmationCode,
                ClinicianName = s.Clinician.Name,
                Amount = s.Amount,
            })
            .ToListAsync();

        return Ok(Result<List<UpcomingSessionDto>>.Success(sessions));
    }

    // ─────────────────────────────────────────────────────────────
    // PATCH /api/v1/Sessions/{sessionId}/meet-link
    // Allows clinician to manually update the meeting link
    // ─────────────────────────────────────────────────────────────
    [HttpPatch("{sessionId}/meet-link")]
    public async Task<IActionResult> UpdateMeetLink(Guid sessionId, [FromBody] UpdateMeetLinkRequest body)
    {
        var session = await _context.Session.FindAsync(sessionId);
        if (session == null)
            return NotFound(Result<bool>.Failure("Session not found."));

        session.MeetLink = body.MeetLink;
        await _context.SaveChangesAsync();

        return Ok(Result<bool>.Success(true, "Meet link updated."));
    }

    // ─────────────────────────────────────────────────────────────
    // POST /api/v1/Sessions/{sessionId}/start
    // Clinician starts the session – records actual start time
    // ─────────────────────────────────────────────────────────────
    [HttpPost("{sessionId}/start")]
    public async Task<IActionResult> StartSession(Guid sessionId, [FromBody] SessionStartRequest body)
    {
        var session = await _context.Session.FindAsync(sessionId);
        if (session == null)
            return NotFound(Result<bool>.Failure("Session not found."));

        if (session.ClinicianId != body.ClinicianId)
            return BadRequest(Result<bool>.Failure("Unauthorized: you are not the clinician for this session."));

        if (session.ActualStartTime.HasValue)
            return BadRequest(Result<bool>.Failure("Session already started."));

        session.ActualStartTime = DateTime.UtcNow;
        session.Status = "InProgress";
        await _context.SaveChangesAsync();

        return Ok(Result<bool>.Success(true, "Session started."));
    }

    // ─────────────────────────────────────────────────────────────
    // POST /api/v1/Sessions/{sessionId}/end
    // Clinician ends the session – computes overtime and releases escrow
    // ─────────────────────────────────────────────────────────────
    [HttpPost("{sessionId}/end")]
    public async Task<IActionResult> EndSession(Guid sessionId, [FromBody] SessionEndRequestBody body)
    {
        var result = await _mediator.Send(new Session_EndRequest
        {
            SessionId = sessionId,
            ClinicianId = body.ClinicianId
        });
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    // ─────────────────────────────────────────────────────────────
    // GET /api/v1/Sessions/earnings/{clinicianId}
    // Returns clinician's wallet balance, escrow, and recent credit transactions
    // ─────────────────────────────────────────────────────────────
    [HttpGet("earnings/{clinicianId}")]
    public async Task<IActionResult> GetEarnings(Guid clinicianId)
    {
        var wallet = await _context.Wallets
            .Include(w => w.Transactions.OrderByDescending(t => t.CreatedTime).Take(50))
            .FirstOrDefaultAsync(w => w.UserId == clinicianId);

        if (wallet == null)
        {
            return Ok(Result<object>.Success(new
            {
                balance = 0m,
                escrowBalance = 0m,
                available = 0m,
                transactions = Array.Empty<object>()
            }));
        }

        var earnings = new
        {
            balance = wallet.Balance,
            escrowBalance = wallet.EscrowBalance,
            available = wallet.Balance - wallet.EscrowBalance,
            transactions = wallet.Transactions
                .Where(t => t.Direction == "Credit")
                .Select(t => new
                {
                    t.TransactionId,
                    t.TransactionType,
                    t.Amount,
                    t.Description,
                    t.CreatedTime
                })
        };

        return Ok(Result<object>.Success(earnings));
    }
}

// ─────────────────────────────────────────────────────────────
// DTOs (Data Transfer Objects) used by the endpoints
// ─────────────────────────────────────────────────────────────
public class UpcomingSessionDto
{
    public Guid SessionId { get; set; }
    public DateTime SessionDate { get; set; }
    public string SessionType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? MeetLink { get; set; }
    public string? ConfirmationCode { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class UpdateMeetLinkRequest
{
    public string? MeetLink { get; set; }
}

public class SessionStartRequest
{
    public Guid ClinicianId { get; set; }
}

public class SessionEndRequestBody
{
    public Guid ClinicianId { get; set; }
}