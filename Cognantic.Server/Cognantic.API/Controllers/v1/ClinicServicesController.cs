using System.ComponentModel.DataAnnotations;
using Cognantic.Application.Features.Admin.ClinicServices;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/organizations/{organizationId:guid}/branches/{branchId:guid}/services")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ClinicServicesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ClinicServicesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // List authorized clinic services
    [HttpGet]
    public async Task<IActionResult> GetClinicServices(
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetClinicServicesQuery(
                User,
                organizationId,
                branchId,
                afterId,
                limit),
            cancellationToken);

        return result == null ? NotFound() : Ok(result);
    }

    // Retrieve an authorized clinic service
    [HttpGet("{serviceId:guid}")]
    public async Task<IActionResult> GetClinicService(
        Guid organizationId,
        Guid branchId,
        Guid serviceId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetClinicServiceQuery(
                User,
                organizationId,
                branchId,
                serviceId),
            cancellationToken);

        return result == null ? NotFound() : Ok(result);
    }

    // Create a clinic service
    [HttpPost]
    public async Task<IActionResult> CreateClinicService(
        Guid organizationId,
        Guid branchId,
        [FromBody] SaveClinicServiceRequest request,
        CancellationToken cancellationToken)
    {
        return await SaveService(
            organizationId,
            branchId,
            null,
            request,
            cancellationToken);
    }

    // Update or publish a clinic service
    [HttpPut("{serviceId:guid}")]
    public async Task<IActionResult> UpdateClinicService(
        Guid organizationId,
        Guid branchId,
        Guid serviceId,
        [FromBody] SaveClinicServiceRequest request,
        CancellationToken cancellationToken)
    {
        return await SaveService(
            organizationId,
            branchId,
            serviceId,
            request,
            cancellationToken);
    }

    private async Task<IActionResult> SaveService(
        Guid organizationId,
        Guid branchId,
        Guid? serviceId,
        SaveClinicServiceRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(
                new SaveClinicServiceCommand(
                    User,
                    organizationId,
                    branchId,
                    serviceId,
                    request.DepartmentId,
                    request.Name,
                    request.IsPublished,
                    request.RowVersion,
                    HttpContext.TraceIdentifier),
                cancellationToken);

            if (result.Status == SaveClinicServiceStatus.Denied)
                return NotFound();

            if (result.Status == SaveClinicServiceStatus.Invalid)
                return BadRequest(new
                {
                    message = "Invalid clinic service details."
                });

            if (result.Status == SaveClinicServiceStatus.Conflict)
                return Conflict(new
                {
                    message = "The clinic service has changed."
                });

            if (serviceId.HasValue)
                return Ok(result.Service);

            return CreatedAtAction(
                nameof(GetClinicService),
                new
                {
                    organizationId,
                    branchId,
                    serviceId = result.Service!.Id
                },
                result.Service);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "The clinic service has changed."
            });
        }
    }
}

public class SaveClinicServiceRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    public Guid? DepartmentId { get; set; }

    [Required]
    public bool? IsPublished { get; set; }

    [MinLength(8)]
    [MaxLength(8)]
    public byte[]? RowVersion { get; set; }
}