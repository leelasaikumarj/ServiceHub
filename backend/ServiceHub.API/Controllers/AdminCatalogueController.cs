using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;

namespace ServiceHub.API.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = AccountRoles.Admin)]
[EnableRateLimiting("catalogue")]
[RequestSizeLimit(16 * 1024)]
public sealed class AdminCatalogueController(ICatalogueService catalogue) : ControllerBase
{
    [HttpGet("service-categories")]
    public async Task<ActionResult<Page<CategoryInfo>>> Categories([FromQuery] PageRequest page, CancellationToken ct) =>
        Ok(await catalogue.CategoriesAsync(page, true, ct));

    [HttpPost("service-categories")]
    public async Task<ActionResult<CategoryInfo>> CreateCategory(CategoryRequest request, CancellationToken ct)
    {
        var result = await catalogue.CreateCategoryAsync(request, ct);
        return Created($"/api/v1/service-categories/{result.Id}", result);
    }

    [HttpPut("service-categories/{id:guid}")]
    public async Task<ActionResult<CategoryInfo>> UpdateCategory(Guid id, CategoryRequest request, CancellationToken ct) =>
        Ok(await catalogue.UpdateCategoryAsync(id, request, ct));

    [HttpPatch("service-categories/{id:guid}/status")]
    public async Task<ActionResult<CategoryInfo>> CategoryStatus(Guid id, StatusRequest request, CancellationToken ct) =>
        Ok(await catalogue.SetCategoryStatusAsync(id, request.IsActive!.Value, ct));

    [HttpGet("services")]
    public async Task<ActionResult<Page<ServiceInfo>>> Services([FromQuery] PageRequest page, CancellationToken ct) =>
        Ok(await catalogue.ServicesAsync(page, true, ct));

    [HttpPost("services")]
    public async Task<ActionResult<ServiceInfo>> CreateService(ServiceRequest request, CancellationToken ct)
    {
        var result = await catalogue.CreateServiceAsync(request, ct);
        return Created($"/api/v1/services/{result.Id}", result);
    }

    [HttpPut("services/{id:guid}")]
    public async Task<ActionResult<ServiceInfo>> UpdateService(Guid id, ServiceRequest request, CancellationToken ct) =>
        Ok(await catalogue.UpdateServiceAsync(id, request, ct));

    [HttpPatch("services/{id:guid}/status")]
    public async Task<ActionResult<ServiceInfo>> ServiceStatus(Guid id, StatusRequest request, CancellationToken ct) =>
        Ok(await catalogue.SetServiceStatusAsync(id, request.IsActive!.Value, ct));
}
