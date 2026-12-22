using Cognantic.Application.Features.Matches;
using MediatR;
using Microsoft.AspNetCore.Mvc;
[NonController]
[ApiController]
[Route("api/v1/[controller]")]
public class MatchController : ControllerBase
{
    private readonly IMediator _mediator;
    public MatchController(IMediator mediator) => _mediator = mediator;

    [HttpPost("find")]
    public async Task<IActionResult> GetMatches([FromBody] MatchRequest request)
    {
        var result = await _mediator.Send(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}