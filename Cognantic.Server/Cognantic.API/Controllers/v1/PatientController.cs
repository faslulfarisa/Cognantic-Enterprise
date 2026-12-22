using Cognantic.Application.Features.Patients;
using Cognantic.Application.Features.Patients.GetDashboard;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;

// Disabled legacy patient controller
[NonController]
[ApiController]
[Route("api/v1/[controller]")]
public class PatientController : ControllerBase
{
    private readonly IMediator _mediator;

    public PatientController(IMediator mediator) => _mediator = mediator;

    [HttpPost("intake")]
    public async Task<IActionResult> SubmitIntake(
        [FromBody] IntakeRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("dashboard/{userId}")]
    public async Task<IActionResult> GetDashboard(Guid userId)
    {
        var result = await _mediator.Send(
            new GetDashboardRequest { UserId = userId });

        return result.IsSuccess ? Ok(result) : NotFound(result);
    }
}

// New secured patient portal controller
[ApiController]
[Authorize]
[Route("api/v1/patient/portal")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PatientPortalController : ControllerBase
{
    private readonly IMediator _mediator;

    public PatientPortalController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Retrieve the current patient's own portal identities
    [HttpGet]
    public async Task<IActionResult> GetPortal(
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetPatientPortalQuery(
                User,
                afterId,
                limit),
            cancellationToken);

        return result == null ? Forbid() : Ok(result);
    }

    // Retrieve an individual owned patient identity
    [HttpGet("{organizationId:guid}/{patientIdentityId:guid}")]
    public async Task<IActionResult> GetPortalIdentity(
        Guid organizationId,
        Guid patientIdentityId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetPatientPortalIdentityQuery(
                User,
                organizationId,
                patientIdentityId),
            cancellationToken);

        return result == null ? NotFound() : Ok(result);
    }
}