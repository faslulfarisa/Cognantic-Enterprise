using System.ComponentModel.DataAnnotations;
using Cognantic.Application.Features.PublicCatalogue;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[AllowAnonymous]
[Route("api/v1/catalogue/services")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PublicCatalogueController : ControllerBase
{
    private readonly IMediator _mediator;

    public PublicCatalogueController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetServices(
        CancellationToken cancellationToken,
        [FromQuery] Guid? afterId = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var result = await _mediator.Send(
            new GetPublicCatalogueQuery(afterId, limit),
            cancellationToken);

        return Ok(result);
    }
}