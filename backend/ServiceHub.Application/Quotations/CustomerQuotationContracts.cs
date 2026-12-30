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
/// <param name="Settlement">The recorded decision and inspection payment.</param>
/// <param name="Actions">What the customer may do now.</param>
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
    decimal? InspectionFeeSnapshot,
    QuotationSettlementInfo Settlement,
    CustomerQuotationActions Actions);

/// <summary>A quotation decision and its inspection payment. Amounts are set only after acceptance.</summary>
/// <param name="DecidedAt">When the customer accepted or rejected.</param>
/// <param name="AgreedAmount">The accepted repair amount.</param>
/// <param name="InspectionCreditAmount">The inspection fee credit applied at acceptance.</param>
/// <param name="PayableAmount">The agreed amount less the credit.</param>
/// <param name="InspectionPayment">The inspection fee payment, when one is owed.</param>
public sealed record QuotationSettlementInfo(
    DateTimeOffset? DecidedAt,
    decimal? AgreedAmount,
    decimal? InspectionCreditAmount,
    decimal? PayableAmount,
    InspectionPaymentInfo? InspectionPayment);

/// <summary>An inspection fee paid directly to the professional.</summary>
/// <param name="Amount">The fee.</param>
/// <param name="Reason">DecideLater or Rejected.</param>
/// <param name="Status">Due, AwaitingConfirmation or Paid.</param>
/// <param name="CustomerMarkedPaidAt">When the customer reported paying.</param>
/// <param name="ConfirmedAt">When the professional confirmed receipt.</param>
public sealed record InspectionPaymentInfo(
    decimal Amount,
    string Reason,
    string Status,
    DateTimeOffset? CustomerMarkedPaidAt,
    DateTimeOffset? ConfirmedAt);

/// <summary>Server-evaluated customer actions for one quotation.</summary>
/// <param name="CanAccept">Whether acceptance is allowed now.</param>
/// <param name="CanReject">Whether rejection is allowed now.</param>
/// <param name="CanDecideLater">Whether Decide Later is allowed now.</param>
/// <param name="CanMarkInspectionPaid">Whether the customer can report paying the inspection fee.</param>
/// <param name="AcceptBlockedReason">Why an open quotation cannot be accepted yet.</param>
/// <param name="CreditIfAcceptedNow">The inspection credit acceptance would apply now.</param>
public sealed record CustomerQuotationActions(
    bool CanAccept,
    bool CanReject,
    bool CanDecideLater,
    bool CanMarkInspectionPaid,
    string? AcceptBlockedReason,
    decimal CreditIfAcceptedNow);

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

/// <summary>Quotation operations for the authenticated customer.</summary>
public interface ICustomerQuotations
{
    /// <summary>Accepts an owned quotation and records the agreed amount and any inspection credit.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="quotationId">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    /// <exception cref="QuotationException">The quotation is not owned or cannot be accepted.</exception>
    Task<CustomerQuotationInfo> AcceptAsync(string userId, Guid quotationId, CancellationToken ct);

    /// <summary>Rejects an owned quotation and records any inspection fee that becomes due.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="quotationId">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    /// <exception cref="QuotationException">The quotation is not owned or cannot be rejected.</exception>
    Task<CustomerQuotationInfo> RejectAsync(string userId, Guid quotationId, CancellationToken ct);

    /// <summary>Defers the decision on an inspected quotation and records the inspection fee as due.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="quotationId">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    /// <exception cref="QuotationException">The quotation is not owned or has no inspection fee to defer with.</exception>
    Task<CustomerQuotationInfo> DecideLaterAsync(string userId, Guid quotationId, CancellationToken ct);

    /// <summary>Records that the customer reports paying the fee; the professional must still confirm.</summary>
    /// <param name="userId">The authenticated Identity user identifier.</param>
    /// <param name="quotationId">The quotation identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated quotation.</returns>
    /// <exception cref="QuotationException">The quotation is not owned or no fee is due.</exception>
    Task<CustomerQuotationInfo> MarkInspectionPaidAsync(string userId, Guid quotationId, CancellationToken ct);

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
