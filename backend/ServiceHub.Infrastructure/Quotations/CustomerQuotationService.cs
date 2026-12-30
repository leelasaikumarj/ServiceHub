using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.Quotations;
using ServiceHub.Domain.Quotations;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Quotations;

/// <summary>Provides owner-scoped customer quotation views.</summary>
public sealed class CustomerQuotationService(ServiceHubDbContext db) : ICustomerQuotations
{
    /// <inheritdoc />
    public async Task<Page<CustomerQuotationInfo>> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var owned = Owned(userId).TagWith("CustomerQuotation.ListOwned");
        var total = await owned.CountAsync(ct);
        var offset = ((long)page.PageNumber - 1) * page.PageSize;
        var rows = offset >= total
            ? []
            : await Project(owned.OrderByDescending(item => item.ServiceRequest.CreatedAt)
                .ThenByDescending(item => item.ServiceRequestId)
                .ThenByDescending(item => item.SubmittedAt)
                .ThenByDescending(item => item.Id))
                .Skip((int)offset).Take(page.PageSize).ToListAsync(ct);
        return new Page<CustomerQuotationInfo>(rows.Select(ToInfo).ToArray(), page.PageNumber, page.PageSize, total);
    }

    /// <inheritdoc />
    public async Task<CustomerQuotationInfo> GetAsync(string userId, Guid quotationId, CancellationToken ct)
    {
        var row = await Project(Owned(userId).TagWith("CustomerQuotation.GetOwned")
                .Where(item => item.Id == quotationId))
            .SingleOrDefaultAsync(ct);
        return row is null ? throw QuotationExceptions.NotOwned() : ToInfo(row);
    }

    /// <inheritdoc />
    public async Task<CustomerQuotationDashboard> GetDashboardAsync(string userId, CancellationToken ct)
    {
        var requests = db.ServiceRequests.AsNoTracking()
            .TagWith("CustomerQuotation.Dashboard")
            .Where(item => item.CustomerProfile.UserId == userId);
        var total = await requests.CountAsync(ct);
        var open = await requests.CountAsync(item => item.Status == ServiceRequestStatus.Open, ct);
        var withQuotations = await requests.CountAsync(item => item.Quotations.Any(), ct);
        var quotationCount = await Owned(userId).TagWith("CustomerQuotation.DashboardCount").CountAsync(ct);
        return new(total, open, withQuotations, quotationCount);
    }

    private IQueryable<Quotation> Owned(string userId) =>
        db.Quotations.AsNoTracking()
            .Where(item => item.ServiceRequest.CustomerProfile.UserId == userId);

    private IQueryable<QuotationRow> Project(IQueryable<Quotation> quotations) =>
        from quotation in quotations
        join user in db.Users.AsNoTracking() on quotation.ProfessionalProfile.UserId equals user.Id
        select new QuotationRow(
            quotation.Id, quotation.ServiceRequestId, quotation.ServiceRequest.Service.Name,
            quotation.ServiceRequest.Description,
            quotation.ServiceRequest.RequestType == ServiceRequestType.NeedsInspection,
            user.FullName, quotation.ProfessionalProfileId,
            db.ProfessionalServices
                .Where(service => service.ProfessionalProfileId == quotation.ProfessionalProfileId
                    && service.ServiceId == quotation.ServiceRequest.ServiceId)
                .Select(service => (int?)service.ExperienceYears)
                .SingleOrDefault(),
            quotation.OriginalAmount,
            quotation.Description, quotation.Status, quotation.SubmittedAt, quotation.ExpiresAt,
            quotation.InspectionIsPaid, quotation.InspectionFeeSnapshot);

    private static CustomerQuotationInfo ToInfo(QuotationRow row) =>
        new(row.Id, row.RequestId, row.ServiceName, row.RequestDescription, row.RequiresInspection,
            row.ProfessionalName, row.ProfessionalProfileId, row.ProfessionalExperienceYears,
            row.Amount, row.Description, row.Status.ToString(), row.SubmittedAt, row.ExpiresAt,
            row.InspectionIsPaid, row.InspectionFeeSnapshot);

    private sealed record QuotationRow(
        Guid Id, Guid RequestId, string ServiceName, string RequestDescription, bool RequiresInspection,
        string ProfessionalName, Guid ProfessionalProfileId, int? ProfessionalExperienceYears,
        decimal Amount, string? Description, QuotationStatus Status,
        DateTimeOffset SubmittedAt, DateTimeOffset ExpiresAt, bool? InspectionIsPaid, decimal? InspectionFeeSnapshot);
}
