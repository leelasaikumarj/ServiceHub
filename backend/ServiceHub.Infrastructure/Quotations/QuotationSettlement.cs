using ServiceHub.Application.Quotations;
using ServiceHub.Domain.Quotations;

namespace ServiceHub.Infrastructure.Quotations;

internal static class QuotationSettlement
{
    public static QuotationSettlementInfo Map(
        QuotationStatus status,
        DateTimeOffset? decidedAt,
        decimal? agreedAmount,
        decimal? inspectionCredit,
        InspectionPayment? payment) =>
        new(
            decidedAt,
            status == QuotationStatus.Accepted ? agreedAmount : null,
            status == QuotationStatus.Accepted ? inspectionCredit : null,
            status == QuotationStatus.Accepted ? agreedAmount - inspectionCredit : null,
            payment is null
                ? null
                : new InspectionPaymentInfo(
                    payment.Amount, payment.Reason.ToString(), payment.Status.ToString(),
                    payment.CustomerMarkedPaidAt, payment.ConfirmedAt));
}
