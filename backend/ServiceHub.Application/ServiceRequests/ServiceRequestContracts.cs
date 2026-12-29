using System.ComponentModel.DataAnnotations;
using ServiceHub.Application.Catalogue;

namespace ServiceHub.Application.ServiceRequests;

/// <summary>Contains client-supplied values needed to create a service request.</summary>
public sealed class CreateServiceRequestRequest
{
    /// <summary>Gets the selected catalogue service identifier.</summary>
    [Required]
    public Guid? ServiceId { get; init; }

    /// <summary>Gets the customer's problem or requirement description.</summary>
    [Required, StringLength(3000, MinimumLength = 1), RegularExpression(@".*\S.*", MatchTimeoutInMilliseconds = 100)]
    public string Description { get; init; } = "";

    /// <summary>Gets the request classification: KnownProblem or NeedsInspection.</summary>
    [Required, RegularExpression("^(KnownProblem|NeedsInspection)$", MatchTimeoutInMilliseconds = 100)]
    public string RequestType { get; init; } = "";

    /// <summary>Gets whether the customer asks for professional inspection.</summary>
    [Required]
    public bool? RequiresInspection { get; init; }

    /// <summary>Gets the selected address snapshot.</summary>
    [Required, StringLength(500, MinimumLength = 1), RegularExpression(@".*\S.*", MatchTimeoutInMilliseconds = 100)]
    public string AddressLine { get; init; } = "";

    /// <summary>Gets the city of the selected address.</summary>
    [Required, StringLength(100), RegularExpression(@".*\S.*", MatchTimeoutInMilliseconds = 100)]
    public string City { get; init; } = "";

    /// <summary>Gets the optional general locality shared with professionals.</summary>
    [StringLength(100)]
    public string? Locality { get; init; }

    /// <summary>Gets the optional state of the selected address.</summary>
    [StringLength(100)]
    public string? State { get; init; }

    /// <summary>Gets the optional six-digit Indian PIN code.</summary>
    [RegularExpression("^[0-9]{6}$", MatchTimeoutInMilliseconds = 100)]
    public string? PostalCode { get; init; }

    /// <summary>Gets the optional landmark.</summary>
    [StringLength(250)]
    public string? Landmark { get; init; }

    /// <summary>Gets the selected latitude in decimal degrees.</summary>
    [Required, Range(typeof(decimal), "-90", "90")]
    public decimal? Latitude { get; init; }

    /// <summary>Gets the selected longitude in decimal degrees.</summary>
    [Required, Range(typeof(decimal), "-180", "180")]
    public decimal? Longitude { get; init; }
}

/// <summary>Contains bounded paging and an optional allow-listed request status filter.</summary>
public sealed class ServiceRequestListQuery
{
    /// <summary>Gets the one-based page number.</summary>
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    /// <summary>Gets the page size, limited to 100.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 10;

    /// <summary>Gets an optional Open, Closed or Cancelled filter.</summary>
    [RegularExpression("^(Open|Closed|Cancelled)$", MatchTimeoutInMilliseconds = 100)]
    public string? Status { get; init; }
}

/// <summary>Returns the service request fields visible to its customer owner.</summary>
public sealed record ServiceRequestInfo(
    Guid Id,
    Guid ServiceId,
    string ServiceName,
    Guid CategoryId,
    string CategoryName,
    string Description,
    string RequestType,
    bool RequiresInspection,
    string AddressLine,
    string? City,
    string? Locality,
    string? State,
    string? PostalCode,
    string? Landmark,
    decimal Latitude,
    decimal Longitude,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ClosedAt,
    DateTimeOffset? CancelledAt);

/// <summary>Represents a safe service-request use-case error and its HTTP status.</summary>
public sealed class ServiceRequestException(string message, int statusCode) : Exception(message)
{
    /// <summary>Gets the HTTP status code associated with the error.</summary>
    public int StatusCode { get; } = statusCode;
}

/// <summary>Defines customer-owned request operations and the expiry-processing port.</summary>
public interface IServiceRequests
{
    /// <summary>Creates a request for the customer profile belonging to the authenticated user.</summary>
    /// <param name="userId">The validated Identity user identifier from the caller's oid claim.</param>
    /// <param name="request">The validated client-supplied request details.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The created request response.</returns>
    Task<ServiceRequestInfo> CreateAsync(string userId, CreateServiceRequestRequest request, CancellationToken ct);

    /// <summary>Returns a page of requests owned by the authenticated customer.</summary>
    /// <param name="userId">The validated Identity user identifier from the caller's oid claim.</param>
    /// <param name="query">Paging and optional status filter.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A page containing only the caller's requests.</returns>
    Task<Page<ServiceRequestInfo>> ListAsync(string userId, ServiceRequestListQuery query, CancellationToken ct);

    /// <summary>Returns one request only when it belongs to the authenticated customer.</summary>
    /// <param name="userId">The validated Identity user identifier from the caller's oid claim.</param>
    /// <param name="id">The request identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The owner's request details.</returns>
    /// <exception cref="ServiceRequestException">The request is missing or not owned by the caller.</exception>
    Task<ServiceRequestInfo> GetAsync(string userId, Guid id, CancellationToken ct);

    /// <summary>Cancels an open request owned by the authenticated customer.</summary>
    /// <param name="userId">The validated Identity user identifier from the caller's oid claim.</param>
    /// <param name="id">The request identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated request details.</returns>
    /// <exception cref="ServiceRequestException">The request is missing, not owned or not open.</exception>
    Task<ServiceRequestInfo> CancelAsync(string userId, Guid id, CancellationToken ct);
}

/// <summary>Defines durable processing for requests whose expiry time has elapsed.</summary>
public interface IServiceRequestExpiryProcessor
{
    /// <summary>Closes eligible open requests whose persisted expiry time is due.</summary>
    /// <param name="now">The current UTC time.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The number of requests closed by this call.</returns>
    Task<int> CloseExpiredAsync(DateTimeOffset now, CancellationToken ct);
}
