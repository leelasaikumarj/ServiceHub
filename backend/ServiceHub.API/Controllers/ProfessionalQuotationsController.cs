using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.Quotations;

namespace ServiceHub.API.Controllers;

[ApiController]
[Route("api/v1/professional")]
[Authorize(Policy = AccountRoles.Professional)]
[EnableRateLimiting("catalogue")]
[RequestSizeLimit(16 * 1024)]
public sealed class ProfessionalQuotationsController(IProfessionalQuotations service) : ControllerBase
{
    [HttpGet("requests")]
    public async Task<ActionResult<Page<ProfessionalRequestInfo>>> ListRequests(
        [FromQuery] ProfessionalRequestQuery query,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.ListAvailableAsync(userId, query, ct));
    }

    [HttpGet("requests/{id:guid}")]
    public async Task<ActionResult<ProfessionalRequestInfo>> GetRequest(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.GetAvailableAsync(userId, id, ct));
    }

    [HttpGet("requests/{id:guid}/quotation-status")]
    public async Task<ActionResult<ProfessionalRequestInfo>> GetRequestQuotationStatus(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.GetAvailableAsync(userId, id, ct));
    }

    [HttpPost("requests/{id:guid}/inspection-assignment")]
    public async Task<ActionResult<ProfessionalRequestInfo>> AcceptInspection(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.AcceptInspectionAsync(userId, id, ct));
    }

    [HttpPost("requests/{id:guid}/inspection-assignment/complete")]
    public async Task<ActionResult<ProfessionalRequestInfo>> CompleteInspection(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.CompleteInspectionAsync(userId, id, ct));
    }

    [HttpPost("quotations")]
    public async Task<ActionResult<QuotationInfo>> Submit(
        [FromBody] SubmitQuotationRequest request,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        var quotation = await service.SubmitAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetQuotation), new { id = quotation.Id }, quotation);
    }

    [HttpGet("quotations")]
    public async Task<ActionResult<Page<QuotationInfo>>> ListQuotations(
        [FromQuery] PageRequest query,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.ListMyAsync(userId, query, ct));
    }

    [HttpGet("quotations/{id:guid}")]
    public async Task<ActionResult<QuotationInfo>> GetQuotation(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.GetMyAsync(userId, id, ct));
    }

    [HttpPost("quotations/{id:guid}/inspection-payment/confirm")]
    public async Task<ActionResult<QuotationInfo>> ConfirmInspectionPayment(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.ConfirmInspectionPaymentAsync(userId, id, ct));
    }

    [HttpGet("quotations/summary")]
    public async Task<ActionResult<ProfessionalQuotationSummary>> GetSummary(
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await service.GetSummaryAsync(userId, ct));
    }

    private string? UserId =>
        User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
        ?? User.FindFirst("oid")?.Value;
}
