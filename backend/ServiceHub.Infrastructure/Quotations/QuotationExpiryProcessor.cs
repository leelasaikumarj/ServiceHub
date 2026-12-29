using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.Quotations;
using ServiceHub.Domain.Quotations;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Quotations;

public sealed class QuotationExpiryProcessor(ServiceHubDbContext db) : IQuotationExpiryProcessor
{
    public Task<int> ExpireDueAsync(DateTimeOffset now, CancellationToken ct) =>
        db.Quotations
            .TagWith("Quotation.Expiry.ExpireDueSubmitted")
            .Where(quotation =>
                quotation.Status == QuotationStatus.Submitted
                && quotation.ExpiresAt <= now)
            .ExecuteUpdateAsync(updates => updates
                .SetProperty(quotation => quotation.Status, QuotationStatus.Expired)
                .SetProperty(quotation => quotation.UpdatedAt, now), ct);
}
