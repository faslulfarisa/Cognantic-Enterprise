using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Cognantic.Application.Common;
using Cognantic.Application.Features.Wallet.Balance;
using Cognantic.Application.Features.Wallet.TopUp;
using Cognantic.Application.Features.Wallet.Withdraw;

namespace Cognantic.API.Controllers;
[NonController]
[ApiController]
[Route("api/v1/[controller]")]
public class WalletController : ControllerBase
{
    private readonly IMediator _mediator;
    public WalletController(IMediator mediator) => _mediator = mediator;

    [HttpPost("topup")]
    public async Task<IActionResult> TopUp([FromBody] Wallet_TopUpRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("balance/{userId:guid}")]
    public async Task<IActionResult> GetBalance(Guid userId)
    {
        var result = await _mediator.Send(new Wallet_BalanceRequest { UserId = userId });
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("withdraw")]
    public async Task<IActionResult> Withdraw([FromBody] Wallet_WithdrawRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}