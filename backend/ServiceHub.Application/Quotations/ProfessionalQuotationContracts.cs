using System.ComponentModel.DataAnnotations;
using ServiceHub.Application.Catalogue;

namespace ServiceHub.Application.Quotations;

public sealed class ProfessionalRequestQuery
{
    [Range(1, int.MaxValue)] public int PageNumber { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 10;
    [StringLength(200)] public string? Search { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? ServiceId { get; init; }
    [RegularExpression("^(KnownProblem|NeedsInspection)$", MatchTimeoutInMilliseconds = 100)]
    public string? RequestType { get; init; }
    public bool? RequiresInspection { get; init; }
    public DateTimeOffset? FromDate { get; init; }
    public DateTimeOffset? ToDate { get; init; }
}

public sealed class SubmitQuotationRequest
{
    [Required] public Guid? ServiceRequestId { get; init; }
    [Required, Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal? Amount { get; init; }
    [StringLength(2000)] public string? Description { get; init; }
    public bool? InspectionIsPaid { get; init; }
}

public sealed record ProfessionalRequestInfo(
    Guid Id,
    Guid ServiceId,
    string ServiceName,
    Guid CategoryId,
    string CategoryName,
    string Description,
    string RequestType,
    bool RequiresInspection,
    string? City,
    string? Locality,
    string? State,
    string? PostalCode,
    decimal Latitude,
    decimal Longitude,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool HasSubmittedQuotation,
    QuotationSummaryInfo? SubmittedQuotation,
    string CustomerDisplayName,
    Guid CustomerProfileId,
    string InspectionAssignmentStatus,
    string? AddressLine,
    string? Landmark,
    decimal? ConfiguredInspectionFee);

public sealed record QuotationSummaryInfo(
    Guid Id,
    string Status,
    decimal OriginalAmount,
    DateTimeOffset SubmittedAt,
    DateTimeOffset ExpiresAt);

public sealed record QuotationInfo(
    Guid Id,
    Guid ServiceRequestId,
    string ServiceName,
    string RequestDescription,
    string? City,
    string? Locality,
    string? State,
    string? PostalCode,
    decimal Latitude,
    decimal Longitude,
    DateTimeOffset RequestCreatedAt,
    DateTimeOffset RequestExpiresAt,
    Guid CategoryId,
    string CategoryName,
    Guid ProfessionalProfileId,
    decimal OriginalAmount,
    string? Description,
    string Status,
    DateTimeOffset SubmittedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool? InspectionIsPaid,
    decimal? InspectionFeeSnapshot,
    string RequestType,
    string CustomerDisplayName,
    Guid CustomerProfileId,
    string InspectionAssignmentStatus,
    string? AddressLine,
    string? Landmark,
    QuotationSettlementInfo Settlement);

public sealed record ProfessionalQuotationSummary(
    int AvailableRequests,
    int QuotedRequests,
    int ActiveQuotations,
    int ExpiredQuotations,
    int PaymentsAwaitingConfirmation);

public sealed class QuotationException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public interface IProfessionalQuotations
{
    Task<Page<ProfessionalRequestInfo>> ListAvailableAsync(string userId, ProfessionalRequestQuery query, CancellationToken ct);
    Task<ProfessionalRequestInfo> GetAvailableAsync(string userId, Guid requestId, CancellationToken ct);
    Task<ProfessionalRequestInfo> AcceptInspectionAsync(string userId, Guid requestId, CancellationToken ct);
    Task<ProfessionalRequestInfo> CompleteInspectionAsync(string userId, Guid requestId, CancellationToken ct);
    Task<QuotationInfo> SubmitAsync(string userId, SubmitQuotationRequest request, CancellationToken ct);
    Task<Page<QuotationInfo>> ListMyAsync(string userId, PageRequest page, CancellationToken ct);
    Task<QuotationInfo> GetMyAsync(string userId, Guid quotationId, CancellationToken ct);
    Task<ProfessionalQuotationSummary> GetSummaryAsync(string userId, CancellationToken ct);
    Task<QuotationInfo> ConfirmInspectionPaymentAsync(string userId, Guid quotationId, CancellationToken ct);
}

public interface IQuotationExpiryProcessor
{
    Task<int> ExpireDueAsync(DateTimeOffset now, CancellationToken ct);
}
