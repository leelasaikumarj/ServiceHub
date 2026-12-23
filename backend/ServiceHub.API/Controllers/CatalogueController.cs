using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceHub.Application.Catalogue;

namespace ServiceHub.API.Controllers;

[ApiController]
[Route("api/v1")]
[AllowAnonymous]
[EnableRateLimiting("catalogue")]
public sealed class CatalogueController(ICatalogueService catalogue) : ControllerBase
{
    [HttpGet("service-categories")]
    public async Task<ActionResult<Page<CategoryInfo>>> Categories([FromQuery] PageRequest page, CancellationToken ct) =>
        Ok(await catalogue.CategoriesAsync(page, false, ct));

    [HttpGet("service-categories/{id:guid}")]
    public async Task<ActionResult<CategoryInfo>> Category(Guid id, CancellationToken ct)
    {
        var result = await catalogue.CategoryAsync(id, false, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("services")]
    public async Task<ActionResult<Page<ServiceInfo>>> Services([FromQuery] PageRequest page, CancellationToken ct) =>
        Ok(await catalogue.ServicesAsync(page, false, ct));

    [HttpGet("services/{id:guid}")]
    public async Task<ActionResult<ServiceInfo>> Service(Guid id, CancellationToken ct)
    {
        var result = await catalogue.ServiceAsync(id, false, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
