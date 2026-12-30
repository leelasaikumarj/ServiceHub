using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;

namespace ServiceHub.API.Controllers;

[ApiController]
[Route("api/v1/professional/services")]
[Authorize(Policy = AccountRoles.Professional)]
[EnableRateLimiting("catalogue")]
[RequestSizeLimit(16 * 1024)]
public sealed class ProfessionalServicesController(IProfessionalServices services) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Page<ProfessionalServiceInfo>>> List([FromQuery] PageRequest page, CancellationToken ct) =>
        UserId is { Length: > 0 } userId
            ? Ok(await services.ListAsync(userId, page, ct)) : Unauthorized();

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProfessionalServiceInfo>> Get(Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await services.GetAsync(userId, id, ct));
    }

    [HttpPost]
    public async Task<ActionResult<ProfessionalServiceInfo>> Add(ProfessionalServiceRequest request, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        var result = await services.AddAsync(userId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProfessionalServiceInfo>> Update(Guid id, ProfessionalServiceUpdateRequest request, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await services.UpdateAsync(userId, id, request, ct));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ProfessionalServiceInfo>> Status(Guid id, StatusRequest request, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await services.SetStatusAsync(userId, id, request.IsActive!.Value, ct));
    }

    [HttpPut("{id:guid}/inspection-fee")]
    public async Task<ActionResult<ProfessionalServiceInfo>> SetInspectionFee(Guid id, InspectionFeeRequest request, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await services.SetInspectionFeeAsync(userId, id, request, ct));
    }

    private string? UserId => User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
        ?? User.FindFirst("oid")?.Value;
}
