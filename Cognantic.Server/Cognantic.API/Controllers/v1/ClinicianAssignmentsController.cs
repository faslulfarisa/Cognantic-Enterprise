using System.ComponentModel.DataAnnotations;
using Cognantic.Application.Features.Admin.ClinicianAssignments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/organizations/{organizationId:guid}/branches/{branchId:guid}/clinician-assignments")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ClinicianAssignmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ClinicianAssignmentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // List authorized clinician assignments
    [HttpGet]
    public async Task<IActionResult> GetClinicianAssignments(
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetClinicianAssignmentsQuery(
                User,
                organizationId,
                branchId,
                afterId,
                limit),
            cancellationToken);

        return result == null ? NotFound() : Ok(result);
    }

    // Retrieve an authorized assignment
    [HttpGet("{assignmentId:guid}")]
    public async Task<IActionResult> GetClinicianAssignment(
        Guid organizationId,
        Guid branchId,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetClinicianAssignmentQuery(
                User,
                organizationId,
                branchId,
                assignmentId),
            cancellationToken);

        return result == null ? NotFound() : Ok(result);
    }

    // Assign a clinician to a branch
    [HttpPost]
    public async Task<IActionResult> CreateClinicianAssignment(
        Guid organizationId,
        Guid branchId,
        [FromBody] CreateClinicianAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        return await SaveAssignment(
            organizationId,
            branchId,
            null,
            request.ClinicianProfileId,
            null,
            cancellationToken);
    }

    // Retire an assignment while preserving its history
    [HttpPost("{assignmentId:guid}/retire")]
    public async Task<IActionResult> RetireClinicianAssignment(
        Guid organizationId,
        Guid branchId,
        Guid assignmentId,
        [FromBody] RetireClinicianAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        return await SaveAssignment(
            organizationId,
            branchId,
            assignmentId,
            null,
            request.RowVersion,
            cancellationToken);
    }

    private async Task<IActionResult> SaveAssignment(
        Guid organizationId,
        Guid branchId,
        Guid? assignmentId,
        Guid? clinicianProfileId,
        byte[]? rowVersion,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(
                new SaveClinicianAssignmentCommand(
                    User,
                    organizationId,
                    branchId,
                    assignmentId,
                    clinicianProfileId,
                    rowVersion,
                    HttpContext.TraceIdentifier),
                cancellationToken);

            if (result.Status ==
                SaveClinicianAssignmentStatus.Denied)
            {
                return NotFound();
            }

            if (result.Status ==
                SaveClinicianAssignmentStatus.Invalid)
            {
                return BadRequest(new
                {
                    message = "Invalid clinician assignment details."
                });
            }

            if (result.Status ==
                SaveClinicianAssignmentStatus.Conflict)
            {
                return Conflict(new
                {
                    message = "The assignment already exists or has changed."
                });
            }

            if (assignmentId.HasValue)
                return Ok(result.Assignment);

            return CreatedAtAction(
                nameof(GetClinicianAssignment),
                new
                {
                    organizationId,
                    branchId,
                    assignmentId = result.Assignment!.Id
                },
                result.Assignment);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "The assignment has changed."
            });
        }
    }
}

public class CreateClinicianAssignmentRequest
{
    [Required]
    public Guid? ClinicianProfileId { get; set; }
}

public class RetireClinicianAssignmentRequest
{
    [Required]
    [MinLength(8)]
    [MaxLength(8)]
    public byte[]? RowVersion { get; set; }
}