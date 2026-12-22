using System.ComponentModel.DataAnnotations;
using Cognantic.Application.Features.Admin.Organizations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Cognantic.Application.Features.Admin.Branches;
using Microsoft.EntityFrameworkCore;
namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/organizations")]
[ResponseCache(NoStore = true,
    Location = ResponseCacheLocation.None)]
public class OrganizationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrganizationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetOrganizations(
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetOrganizationsQuery(User, afterId, limit),
            cancellationToken);

        if (result == null)
            return Forbid();

        return Ok(result);
    }

    [HttpGet("{organizationId:guid}")]
    public async Task<IActionResult> GetOrganization(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetOrganizationQuery(User, organizationId),
            cancellationToken);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    // List branches within authorized scope
    [HttpGet("{organizationId:guid}/branches")]
    public async Task<IActionResult> GetBranches(
        Guid organizationId,
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetBranchesQuery(
                User,
                organizationId,
                afterId,
                limit),
            cancellationToken);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    // Retrieve a single authorized branch
    [HttpGet("{organizationId:guid}/branches/{branchId:guid}")]
    public async Task<IActionResult> GetBranch(
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetBranchQuery(
                User,
                organizationId,
                branchId),
            cancellationToken);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    // Provision a branch within an authorized organization
    [HttpPost("{organizationId:guid}/branches")]
    public async Task<IActionResult> CreateBranch(
        Guid organizationId,
        [FromBody] CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new CreateBranchCommand(
                User,
                organizationId,
                request.Name,
                HttpContext.TraceIdentifier),
            cancellationToken);

        if (result.Status == CreateBranchStatus.Denied)
            return NotFound();

        if (result.Status == CreateBranchStatus.Invalid)
            return BadRequest(new
            {
                message = "Invalid branch name."
            });

        return CreatedAtAction(
            nameof(GetBranch),
            new
            {
                organizationId,
                branchId = result.Branch!.Id
            },
            result.Branch);
    }
    // Update authorized branch details
    [HttpPut("{organizationId:guid}/branches/{branchId:guid}")]
    public async Task<IActionResult> UpdateBranch(
        Guid organizationId,
        Guid branchId,
        [FromBody] UpdateBranchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(
                new UpdateBranchCommand(
                    User,
                    organizationId,
                    branchId,
                    request.Name,
                    request.RowVersion,
                    HttpContext.TraceIdentifier),
                cancellationToken);

            return result.Status switch
            {
                UpdateBranchStatus.Denied => NotFound(),

                UpdateBranchStatus.Invalid => BadRequest(
                    new { message = "Invalid branch details." }),

                UpdateBranchStatus.Conflict => Conflict(
                    new { message = "Branch changed. Refresh and retry." }),

                UpdateBranchStatus.Updated => Ok(result.Branch),

                _ => StatusCode(500)
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "Branch changed. Refresh and retry."
            });
        }
    }
    // Update authorized organization details
[HttpPut("{organizationId:guid}")]
public async Task<IActionResult> UpdateOrganization(
    Guid organizationId,
    [FromBody] UpdateOrganizationRequest request,
    CancellationToken cancellationToken)
{
    try
    {
        var result = await _mediator.Send(
            new UpdateOrganizationCommand(
                User,
                organizationId,
                request.Name,
                request.RowVersion,
                HttpContext.TraceIdentifier),
            cancellationToken);

        return result.Status switch
        {
            UpdateOrganizationStatus.Denied => NotFound(),

            UpdateOrganizationStatus.Invalid => BadRequest(
                new { message = "Invalid organization details." }),

            UpdateOrganizationStatus.Conflict => Conflict(
                new { message = "Organization changed. Refresh and retry." }),

            UpdateOrganizationStatus.Updated =>
                Ok(result.Organization),

            _ => StatusCode(500)
        };
    }
    catch (DbUpdateConcurrencyException)
    {
        return Conflict(new
        {
            message = "Organization changed. Refresh and retry."
        });
    }
}
}
public class CreateBranchRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;
}

public class UpdateBranchRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(8)]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class UpdateOrganizationRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(8)]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}