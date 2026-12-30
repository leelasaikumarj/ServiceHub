using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Domain.Quotations;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.ServiceRequests;

/// <summary>Closes due requests with one idempotent database update.</summary>
public sealed class ServiceRequestExpiryProcessor(ServiceHubDbContext db) : IServiceRequestExpiryProcessor
{
    /// <inheritdoc />
    public Task<int> CloseExpiredAsync(DateTimeOffset now, CancellationToken ct) =>
        db.ServiceRequests
            .TagWith("ServiceRequest.Expiry.CloseDueOpenRequests")
            .Where(request =>
                request.Status == ServiceRequestStatus.Open
                && request.ExpiresAt <= now
                && !request.Quotations.Any(quotation =>
                    quotation.Status == QuotationStatus.Accepted
                    || (quotation.Status == QuotationStatus.Submitted && quotation.ExpiresAt > now)))
            .ExecuteUpdateAsync(updates => updates
                .SetProperty(request => request.Status, ServiceRequestStatus.Closed)
                .SetProperty(request => request.ClosedAt, now)
                .SetProperty(request => request.UpdatedAt, now), ct);
}
