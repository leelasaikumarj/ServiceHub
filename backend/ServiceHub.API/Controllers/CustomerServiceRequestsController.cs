using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.ServiceRequests;

namespace ServiceHub.API.Controllers;

/// <summary>Exposes customer-owned service request operations.</summary>
[ApiController]
[Route("api/v1/customer/service-requests")]
[Authorize(Policy = AccountRoles.Customer)]
[EnableRateLimiting("catalogue")]
[RequestSizeLimit(16 * 1024)]
public sealed class CustomerServiceRequestsController(IServiceRequests serviceRequests) : ControllerBase
{
    /// <summary>Creates a request for the authenticated customer's profile.</summary>
    /// <param name="request">The selected service, description, request type and location snapshot.</param>
    /// <param name="ct">The request cancellation token.</param>
    /// <returns>The created request and a location header.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ServiceRequestInfo), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ServiceRequestInfo>> Create(
        [FromBody] CreateServiceRequestRequest request,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId)
            return Unauthorized();

        var result = await serviceRequests.CreateAsync(userId, request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    /// <summary>Lists requests belonging only to the authenticated customer.</summary>
    /// <param name="query">The bounded page and optional status filter.</param>
    /// <param name="ct">The request cancellation token.</param>
    /// <returns>A page of the customer's requests.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(Page<ServiceRequestInfo>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Page<ServiceRequestInfo>>> List(
        [FromQuery] ServiceRequestListQuery query,
        CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId)
            return Unauthorized();

        return Ok(await serviceRequests.ListAsync(userId, query, ct));
    }

    /// <summary>Gets one request only when it belongs to the authenticated customer.</summary>
    /// <param name="id">The request identifier.</param>
    /// <param name="ct">The request cancellation token.</param>
    /// <returns>The owner's request details.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ServiceRequestInfo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ServiceRequestInfo>> Get([FromRoute] Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId)
            return Unauthorized();

        return Ok(await serviceRequests.GetAsync(userId, id, ct));
    }

    /// <summary>Cancels an open request owned by the authenticated customer.</summary>
    /// <param name="id">The request identifier.</param>
    /// <param name="ct">The request cancellation token.</param>
    /// <returns>The request after its cancellation transition.</returns>
    [HttpPatch("{id:guid}/cancel")]
    [ProducesResponseType(typeof(ServiceRequestInfo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ServiceRequestInfo>> Cancel([FromRoute] Guid id, CancellationToken ct)
    {
        if (UserId is not { Length: > 0 } userId)
            return Unauthorized();

        return Ok(await serviceRequests.CancelAsync(userId, id, ct));
    }

    private string? UserId =>
        User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
        ?? User.FindFirst("oid")?.Value;
}
