using ServiceHub.Application.Catalogue;

namespace ServiceHub.Application.Quotations;

/// <summary>Fields visible to the customer who owns the associated request.</summary>
/// <param name="Id">The quotation identifier.</param>
/// <param name="ServiceRequestId">The associated request reference.</param>
/// <param name="ServiceName">The requested service name.</param>
/// <param name="RequestDescription">The customer's request description.</param>
/// <param name="RequiresInspection">Whether the customer requested an inspection.</param>
/// <param name="ProfessionalName">The submitting professional's name.</param>
/// <param name="ProfessionalProfileId">The submitting professional's profile identifier.</param>
/// <param name="ProfessionalExperienceYears">The professional's current experience for the service, when available.</param>
/// <param name="OriginalAmount">The original proposed amount.</param>
/// <param name="Description">The original quotation description, if supplied.</param>
/// <param name="Status">The quotation status.</param>
/// <param name="SubmittedAt">The submission time.</param>
/// <param name="ExpiresAt">The expiry time.</param>
/// <param name="InspectionIsPaid">Whether inspection is paid, or null for direct or legacy quotations.</param>
/// <param name="InspectionFeeSnapshot">The agreed inspection fee at submission, when available.</param>
public sealed record CustomerQuotationInfo(
    Guid Id,
    Guid ServiceRequestId,
    string ServiceName,
    string RequestDescription,
    bool RequiresInspection,
    string ProfessionalName,
    Guid ProfessionalProfileId,
    int? ProfessionalExperienceYears,
    decimal OriginalAmount,
    string? Description,
    string Status,
    DateTimeOffset SubmittedAt,
    DateTimeOffset ExpiresAt,
    bool? InspectionIsPaid,
    decimal? InspectionFeeSnapshot);

/// <summary>Request and quotation totals belonging to the authenticated customer.</summary>
/// <param name="TotalRequests">The total number of owned requests.</param>
/// <param name="OpenRequests">The number of open owned requests.</param>
/// <param name="RequestsWithQuotations">The number of owned requests with quotations.</param>
/// <param name="TotalQuotations">The number of quotations on owned requests.</param>
public sealed record CustomerQuotationDashboard(
    int TotalRequests,
    int OpenRequests,
    int RequestsWithQuotations,
    int TotalQuotations);

/// <summary>Read-only quotation operations for the authenticated customer.</summary>
public interface ICustomerQuotations
{
    /// <summary>Lists quotations for the customer's requests.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="page">The bounded page request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A page of received quotations.</returns>
    Task<Page<CustomerQuotationInfo>> ListAsync(string userId, PageRequest page, CancellationToken ct);

    /// <summary>Returns a quotation only if its request belongs to the customer.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="quotationId">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The owned quotation.</returns>
    /// <exception cref="QuotationException">The quotation is missing or belongs to another customer.</exception>
    Task<CustomerQuotationInfo> GetAsync(string userId, Guid quotationId, CancellationToken ct);

    /// <summary>Returns counts for requests and quotations owned by the customer.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The customer's request and quotation counts.</returns>
    Task<CustomerQuotationDashboard> GetDashboardAsync(string userId, CancellationToken ct);
}
