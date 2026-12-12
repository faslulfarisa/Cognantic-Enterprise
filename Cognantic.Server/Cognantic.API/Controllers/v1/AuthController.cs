using Cognantic.Application.Common;
using Cognantic.Application.Features.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<Result<LoginResponse>>> Login([FromBody] LoginRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : Unauthorized(result);
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<Result<RegisterResponse>>> Register([FromBody] RegisterRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

   
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<ActionResult<Result<ForgotPasswordResponse>>> ForgotPassword(
        [FromBody] ForgotPasswordRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

   
    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<ActionResult<Result<ResetPasswordResponse>>> ResetPassword(
        [FromBody] ResetPasswordRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}