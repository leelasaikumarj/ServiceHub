using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.ServiceRequests;

namespace ServiceHub.Domain.Quotations;

/// <summary>Stores an immutable professional original quotation for a customer request.</summary>
public sealed class Quotation
{
    private Quotation() { }

    public Guid Id { get; private set; }
    public Guid ServiceRequestId { get; private set; }
    public ServiceRequest ServiceRequest { get; private set; } = null!;
    public Guid ProfessionalProfileId { get; private set; }
    public ProfessionalProfile ProfessionalProfile { get; private set; } = null!;
    public decimal OriginalAmount { get; private set; }
    public string? Description { get; private set; }
    public bool? InspectionIsPaid { get; private set; }
    public decimal? InspectionFeeSnapshot { get; private set; }
    public QuotationStatus Status { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecidedByUserId { get; private set; }
    public decimal? AgreedAmount { get; private set; }
    public decimal? InspectionCreditAmount { get; private set; }
    public InspectionPayment? InspectionPayment { get; private set; }

    public void Accept(string userId, decimal inspectionCredit, DateTimeOffset now)
    {
        Decide(QuotationStatus.Accepted, userId, now);
        AgreedAmount = OriginalAmount;
        InspectionCreditAmount = inspectionCredit;
    }

    public void Reject(string userId, DateTimeOffset now) => Decide(QuotationStatus.Rejected, userId, now);

    private void Decide(QuotationStatus status, string userId, DateTimeOffset now)
    {
        if (Status != QuotationStatus.Submitted || ExpiresAt <= now)
            throw new InvalidOperationException("Only a submitted, unexpired quotation can be decided.");
        Status = status;
        DecidedByUserId = userId;
        DecidedAt = now;
        UpdatedAt = now;
    }

    public static Quotation Create(
        Guid id,
        Guid serviceRequestId,
        Guid professionalProfileId,
        decimal originalAmount,
        string? description,
        DateTimeOffset expiresAt,
        DateTimeOffset now,
        bool? inspectionIsPaid = null,
        decimal? inspectionFeeSnapshot = null)
    {
        if (id == Guid.Empty || serviceRequestId == Guid.Empty || professionalProfileId == Guid.Empty)
            throw new ArgumentException("Quotation and ownership identifiers must be valid.");
        if (originalAmount <= 0)
            throw new ArgumentException("The quotation amount must be greater than zero.");
        if (description?.Length > 2000)
            throw new ArgumentException("The quotation description must be at most 2000 characters.");
        if ((inspectionIsPaid is null) != (inspectionFeeSnapshot is null)
            || inspectionFeeSnapshot < 0
            || (inspectionIsPaid == false && inspectionFeeSnapshot != 0))
            throw new ArgumentException("The inspection fee snapshot does not match the inspection option.");

        return new Quotation
        {
            Id = id,
            ServiceRequestId = serviceRequestId,
            ProfessionalProfileId = professionalProfileId,
            OriginalAmount = originalAmount,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            InspectionIsPaid = inspectionIsPaid,
            InspectionFeeSnapshot = inspectionFeeSnapshot,
            Status = QuotationStatus.Submitted,
            SubmittedAt = now,
            ExpiresAt = expiresAt,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool TryExpire(DateTimeOffset now)
    {
        if (Status != QuotationStatus.Submitted || ExpiresAt > now)
            return false;
        Status = QuotationStatus.Expired;
        UpdatedAt = now;
        return true;
    }
}
