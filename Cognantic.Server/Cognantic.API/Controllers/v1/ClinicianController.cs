// Cognantic.API/Controllers/v1/ClinicianController.cs
// Extended with:
//   POST /api/v1/Clinician/register              → Clinician_RegisterRequest
//   GET  /api/v1/Clinician/{id}/patient-requests → Clinician_GetPatientRequestsRequest
//   POST /api/v1/Clinician/request-action        → Clinician_HandleRequestRequest

using Cognantic.Application.Features.Clinicians.GetAvailableSlots;
using Cognantic.Application.Features.Clinicians.GetPlanner;
using Cognantic.Application.Features.Clinicians.Register;
using Cognantic.Application.Features.Clinicians.GetPatientRequests;
using Cognantic.Application.Features.Clinicians.HandleRequest;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ProjectCognantic.API.Controllers.v1;
[NonController]
[ApiController]
[Route("api/v1/[controller]")]
public class ClinicianController : ControllerBase
{
    private readonly IMediator _mediator;
    public ClinicianController(IMediator mediator) => _mediator = mediator;

    // ── Existing endpoints ───────────────────────────────────────

    [HttpGet("{id}/slots")]
    public async Task<IActionResult> GetSlots(Guid id, [FromQuery] DateTime date)
    {
        var result = await _mediator.Send(new GetAvailableSlotRequest { ClinicianId = id, Date = date });
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("planner/{clinicianId}")]
    public async Task<IActionResult> GetPlanner(Guid clinicianId)
    {
        var result = await _mediator.Send(new GetPlannerRequest { ClinicianId = clinicianId });
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    // ── New: Clinician self-registration ─────────────────────────
    // Submits a registration request; VettingStatus = "Pending" until Admin approves.

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] Clinician_RegisterRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    // ── New: Get patient requests assigned to this clinician ─────

    [HttpGet("{clinicianId}/patient-requests")]
    public async Task<IActionResult> GetPatientRequests(Guid clinicianId)
    {
        var result = await _mediator.Send(
            new Clinician_GetPatientRequestsRequest { ClinicianId = clinicianId });
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    // Declined requests are surfaced to Admin for reassignment.

    [HttpPost("request-action")]
    public async Task<IActionResult> HandleRequest([FromBody] Clinician_HandleRequestRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}