using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.Quotations;

namespace ServiceHub.API.Controllers;

/// <summary>Exposes quotations and decisions for the authenticated customer's requests.</summary>
[ApiController]
[Route("api/v1/customer/quotations")]
[Authorize(Policy = AccountRoles.Customer)]
[EnableRateLimiting("catalogue")]
public sealed class CustomerQuotationsController(ICustomerQuotations quotations) : ControllerBase
{
    /// <summary>Lists quotations for the customer's requests.</summary>
    /// <param name="page">The bounded page request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A page of received quotations.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(Page<CustomerQuotationInfo>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Page<CustomerQuotationInfo>>> List([FromQuery] PageRequest page, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.ListAsync(userId, page, ct));
    }

    /// <summary>Returns a quotation when its request belongs to the customer.</summary>
    /// <param name="id">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The owned quotation.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CustomerQuotationInfo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<CustomerQuotationInfo>> Get(Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.GetAsync(userId, id, ct));
    }

    /// <summary>Returns request and quotation counts for the customer dashboard.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>Counts for the customer's requests and quotations.</returns>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(CustomerQuotationDashboard), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<CustomerQuotationDashboard>> Summary(CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.GetDashboardAsync(userId, ct));
    }

    /// <summary>Accepts a quotation owned by the customer.</summary>
    /// <param name="id">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult<CustomerQuotationInfo>> Accept(Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.AcceptAsync(userId, id, ct));
    }

    /// <summary>Rejects a quotation owned by the customer.</summary>
    /// <param name="id">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<CustomerQuotationInfo>> Reject(Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.RejectAsync(userId, id, ct));
    }

    /// <summary>Defers the decision and records the inspection fee as due.</summary>
    /// <param name="id">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    [HttpPost("{id:guid}/decide-later")]
    public async Task<ActionResult<CustomerQuotationInfo>> DecideLater(Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.DecideLaterAsync(userId, id, ct));
    }

    /// <summary>Records that the customer reports paying the inspection fee.</summary>
    /// <param name="id">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    [HttpPost("{id:guid}/inspection-payment/mark-paid")]
    public async Task<ActionResult<CustomerQuotationInfo>> MarkInspectionPaid(Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId) return Unauthorized();
        return Ok(await quotations.MarkInspectionPaidAsync(userId, id, ct));
    }

    private string? UserId =>
        User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
        ?? User.FindFirst("oid")?.Value;
}
