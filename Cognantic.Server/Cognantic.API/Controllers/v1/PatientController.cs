using Cognantic.Application.Features.Patients;
using Cognantic.Application.Features.Patients.GetDashboard;
using MediatR;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/[controller]")]
public class PatientController : ControllerBase
{
    private readonly IMediator _mediator;
    public PatientController(IMediator mediator) => _mediator = mediator;

    [HttpPost("intake")]
    public async Task<IActionResult> SubmitIntake([FromBody] IntakeRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
    [HttpGet("dashboard/{userId}")]
    public async Task<IActionResult> GetDashboard(Guid userId)
    {
        var result = await _mediator.Send(new GetDashboardRequest { UserId = userId });
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }
}