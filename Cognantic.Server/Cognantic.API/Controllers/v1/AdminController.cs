// Cognantic.API/Controllers/v1/AdminController.cs
// Extended with:
//   GET  /api/v1/Admin/withdrawal-requests?pendingOnly=true
//   POST /api/v1/Admin/withdrawal-action

using Cognantic.Application.Features.Admin.GetStats;
using Cognantic.Application.Features.Admin.GetVettingList;
using Cognantic.Application.Features.Admin.VettingAction;
using Cognantic.Application.Features.Admin.WithdrawalApproval;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ProjectCognantic.API.Controllers.v1;
[NonController]
[ApiController]
[Route("api/v1/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IMediator _mediator;
    public AdminController(IMediator mediator) => _mediator = mediator;

    // ── Existing endpoints ───────────────────────────────────────

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var result = await _mediator.Send(new GetAdminStatsRequest());
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("vetting-list")]
    public async Task<IActionResult> GetVettingList([FromQuery] bool pendingOnly = true)
    {
        var result = await _mediator.Send(new VettingListRequest { PendingOnly = pendingOnly });
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("vetting-action")]
    public async Task<IActionResult> ProcessVetting([FromBody] VettingActionRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("withdrawal-requests")]
    public async Task<IActionResult> GetWithdrawalRequests([FromQuery] bool pendingOnly = true)
    {
        var result = await _mediator.Send(
            new Admin_GetWithdrawalRequestsRequest { PendingOnly = pendingOnly });
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("withdrawal-action")]
    public async Task<IActionResult> ProcessWithdrawal([FromBody] Admin_WithdrawalActionRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}