namespace ServiceHub.Domain.Quotations;

public enum InspectionPaymentStatus
{
    Due,
    AwaitingConfirmation,
    Paid
}

public enum InspectionPaymentReason
{
    DecideLater,
    Rejected
}

/// <summary>Tracks an inspection fee the customer pays the professional directly, outside the application.</summary>
public sealed class InspectionPayment
{
    private const decimal CreditRate = 0.5m;
    private static readonly TimeSpan CreditWindow = TimeSpan.FromDays(7);

    private InspectionPayment() { }

    public Guid Id { get; private set; }
    public Guid QuotationId { get; private set; }
    public decimal Amount { get; private set; }
    public InspectionPaymentReason Reason { get; private set; }
    public InspectionPaymentStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CustomerMarkedPaidAt { get; private set; }
    public string? CustomerUserId { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public string? ConfirmedByUserId { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static InspectionPayment Create(
        Guid id, Guid quotationId, decimal amount, InspectionPaymentReason reason, DateTimeOffset now)
    {
        if (id == Guid.Empty || quotationId == Guid.Empty)
            throw new ArgumentException("Inspection payment identifiers must be valid.");
        if (amount <= 0)
            throw new ArgumentException("The inspection fee must be greater than zero.", nameof(amount));

        return new InspectionPayment
        {
            Id = id,
            QuotationId = quotationId,
            Amount = amount,
            Reason = reason,
            Status = InspectionPaymentStatus.Due,
            CreatedAt = now
        };
    }

    public bool TryMarkPaidByCustomer(string userId, DateTimeOffset now)
    {
        if (Status != InspectionPaymentStatus.Due)
            return false;
        Status = InspectionPaymentStatus.AwaitingConfirmation;
        CustomerMarkedPaidAt = now;
        CustomerUserId = userId;
        return true;
    }

    public bool TryConfirmReceipt(string userId, DateTimeOffset now)
    {
        if (Status != InspectionPaymentStatus.AwaitingConfirmation)
            return false;
        Status = InspectionPaymentStatus.Paid;
        ConfirmedAt = now;
        ConfirmedByUserId = userId;
        return true;
    }

    /// <summary>Returns the credit for accepting the quotation now: half of a fee confirmed within seven days.</summary>
    public decimal CreditFor(decimal quotationAmount, DateTimeOffset now) =>
        Status == InspectionPaymentStatus.Paid && now <= ConfirmedAt!.Value + CreditWindow
            ? Math.Min(Math.Round(Amount * CreditRate, 2, MidpointRounding.AwayFromZero), quotationAmount)
            : 0m;
}
