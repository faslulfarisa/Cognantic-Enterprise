using System.ComponentModel.DataAnnotations;
using Cognantic.Application.Features.Admin.Departments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/organizations/{organizationId:guid}/branches/{branchId:guid}/departments")]
[ResponseCache(NoStore = true,
    Location = ResponseCacheLocation.None)]
public class DepartmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public DepartmentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // List departments within authorized branch scope
    [HttpGet]
    public async Task<IActionResult> GetDepartments(
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetDepartmentsQuery(
                User,
                organizationId,
                branchId,
                afterId,
                limit),
            cancellationToken);

        return result == null
            ? NotFound()
            : Ok(result);
    }

    // Create a department
    [HttpPost]
    public Task<IActionResult> CreateDepartment(
        Guid organizationId,
        Guid branchId,
        [FromBody] SaveDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        return SaveDepartment(
            organizationId,
            branchId,
            null,
            request,
            cancellationToken);
    }

    // Update a department
    [HttpPut("{departmentId:guid}")]
    public Task<IActionResult> UpdateDepartment(
        Guid organizationId,
        Guid branchId,
        Guid departmentId,
        [FromBody] SaveDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        return SaveDepartment(
            organizationId,
            branchId,
            departmentId,
            request,
            cancellationToken);
    }

    private async Task<IActionResult> SaveDepartment(
        Guid organizationId,
        Guid branchId,
        Guid? departmentId,
        SaveDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(
                new SaveDepartmentCommand(
                    User,
                    organizationId,
                    branchId,
                    departmentId,
                    request.Name,
                    request.RowVersion,
                    HttpContext.TraceIdentifier),
                cancellationToken);

            if (result.Status == SaveDepartmentStatus.Denied)
                return NotFound();

            if (result.Status == SaveDepartmentStatus.Invalid)
                return BadRequest(new
                {
                    message = "Invalid department details."
                });

            if (result.Status == SaveDepartmentStatus.Conflict)
                return Conflict(new
                {
                    message = "Department changed. Refresh and retry."
                });

            if (departmentId.HasValue)
                return Ok(result.Department);

            return CreatedAtAction(
                nameof(GetDepartment),
                new
                {
                    organizationId,
                    branchId,
                    departmentId = result.Department!.Id
                },
                result.Department);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "Department changed. Refresh and retry."
            });
        }
    }
    // Retrieve one authorized department
    [HttpGet("{departmentId:guid}")]
    public async Task<IActionResult> GetDepartment(
        Guid organizationId,
        Guid branchId,
        Guid departmentId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetDepartmentQuery(
                User,
                organizationId,
                branchId,
                departmentId),
            cancellationToken);

        return result == null
            ? NotFound()
            : Ok(result);
    }
}
public class SaveDepartmentRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [MinLength(8)]
    [MaxLength(8)]
    public byte[]? RowVersion { get; set; }
}