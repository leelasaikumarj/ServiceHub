using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.Quotations;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.Quotations;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Infrastructure.Persistence;
using DomainQuotation = ServiceHub.Domain.Quotations.Quotation;
using DomainRequest = ServiceHub.Domain.ServiceRequests.ServiceRequest;

namespace ServiceHub.Infrastructure.Quotations;

public sealed class ProfessionalQuotationService(ServiceHubDbContext db, TimeProvider timeProvider) : IProfessionalQuotations
{
    public async Task<Page<ProfessionalRequestInfo>> ListAvailableAsync(
        string userId,
        ProfessionalRequestQuery query,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        var owned = EligibleRequests(userId, profile.Id, now);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            owned = owned.Where(request =>
                request.Service.Name.Contains(search) ||
                request.Service.Category.Name.Contains(search) ||
                request.Description.Contains(search));
        }
        if (query.CategoryId.HasValue)
            owned = owned.Where(request => request.Service.CategoryId == query.CategoryId);
        if (query.ServiceId.HasValue)
            owned = owned.Where(request => request.ServiceId == query.ServiceId);
        if (!string.IsNullOrWhiteSpace(query.RequestType)
            && Enum.TryParse<ServiceRequestType>(query.RequestType, false, out var requestType))
            owned = owned.Where(request => request.RequestType == requestType);
        if (query.RequiresInspection.HasValue)
            owned = owned.Where(request => request.RequiresInspection == query.RequiresInspection);
        if (query.FromDate.HasValue)
            owned = owned.Where(request => request.CreatedAt >= query.FromDate);
        if (query.ToDate.HasValue)
            owned = owned.Where(request => request.CreatedAt <= query.ToDate);

        var rows = owned
            .TagWith("ProfessionalRequest.ListEligible")
            .OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id);
        var total = await rows.CountAsync(ct);
        var offset = ((long)query.PageNumber - 1) * query.PageSize;
        var items = offset >= total
            ? []
            : await rows.Skip((int)offset).Take(query.PageSize)
                .Include(request => request.Service).ThenInclude(service => service.Category)
                .ToListAsync(ct);
        var requestIds = items.Select(request => request.Id).ToArray();
        var submittedQuotes = await db.Quotations.AsNoTracking()
            .Where(quotation =>
                requestIds.Contains(quotation.ServiceRequestId)
                && quotation.ProfessionalProfileId == profile.Id
                && quotation.Status == QuotationStatus.Submitted)
            .ToDictionaryAsync(
                quotation => quotation.ServiceRequestId,
                quotation => new QuotationSummaryInfo(
                    quotation.Id,
                    quotation.Status.ToString(),
                    quotation.OriginalAmount,
                    quotation.SubmittedAt,
                    quotation.ExpiresAt),
                ct);

        return new Page<ProfessionalRequestInfo>(
            items.Select(request => MapRequest(
                request,
                submittedQuotes.GetValueOrDefault(request.Id))).ToArray(),
            query.PageNumber, query.PageSize, total);
    }

    public async Task<ProfessionalRequestInfo> GetAvailableAsync(
        string userId,
        Guid requestId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        var request = await EligibleRequests(userId, profile.Id, now)
            .Include(item => item.Service).ThenInclude(item => item.Category)
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == requestId, ct)
            ?? throw QuotationExceptions.NotAvailable();
        var quote = await db.Quotations.AsNoTracking()
            .Where(item => item.ServiceRequestId == requestId
                && item.ProfessionalProfileId == profile.Id
                && item.Status == QuotationStatus.Submitted)
            .Select(item => new QuotationSummaryInfo(
                item.Id, item.Status.ToString(), item.OriginalAmount,
                item.SubmittedAt, item.ExpiresAt))
            .SingleOrDefaultAsync(ct);
        return MapRequest(request, quote);
    }

    public async Task<QuotationInfo> SubmitAsync(
        string userId,
        SubmitQuotationRequest request,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var profile = await db.ProfessionalProfiles
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        var serviceRequest = await db.ServiceRequests
            .Include(item => item.CustomerProfile)
            .Include(item => item.Service).ThenInclude(item => item.Category)
            .Include(item => item.Quotations)
            .SingleOrDefaultAsync(item => item.Id == request.ServiceRequestId, ct)
            ?? throw QuotationExceptions.NotAvailable();

        if (serviceRequest.Status != ServiceRequestStatus.Open || serviceRequest.ExpiresAt <= now)
            throw QuotationExceptions.NotAvailable();
        if (serviceRequest.CustomerProfile.UserId == userId)
            throw QuotationExceptions.NotAvailable();
        if (!serviceRequest.Service.IsActive || !serviceRequest.Service.Category.IsActive)
            throw QuotationExceptions.NotAvailable();

        var association = await db.ProfessionalServices.AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.ProfessionalProfileId == profile.Id
                && item.ServiceId == serviceRequest.ServiceId
                && item.IsActive,
                ct);
        if (association is null)
            throw QuotationExceptions.NotEligible();

        if (serviceRequest.Quotations.Any(item =>
            item.ProfessionalProfileId == profile.Id && item.Status == QuotationStatus.Submitted))
            throw QuotationExceptions.Duplicate();

        var expiry = now.AddDays(7) < serviceRequest.ExpiresAt
            ? now.AddDays(7)
            : serviceRequest.ExpiresAt;
        var quotation = DomainQuotation.Create(
            Guid.NewGuid(),
            serviceRequest.Id,
            profile.Id,
            request.Amount!.Value,
            request.Description,
            expiry,
            now);
        db.Quotations.Add(quotation);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw QuotationExceptions.Duplicate();
        }
        await transaction.CommitAsync(ct);
        return MapQuotation(quotation, profile.Id, serviceRequest);
    }

    public async Task<Page<QuotationInfo>> ListMyAsync(
        string userId,
        PageRequest page,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var query = db.Quotations.AsNoTracking()
            .TagWith("ProfessionalQuotation.ListOwned")
            .Where(item => item.ProfessionalProfileId == profile.Id)
            .OrderByDescending(item => item.SubmittedAt)
            .ThenByDescending(item => item.Id);
        var total = await query.CountAsync(ct);
        var offset = ((long)page.PageNumber - 1) * page.PageSize;
        var rows = offset >= total
            ? []
            : await query.Skip((int)offset).Take(page.PageSize)
                .Include(item => item.ServiceRequest).ThenInclude(item => item.Service).ThenInclude(item => item.Category)
                .ToListAsync(ct);
        return new Page<QuotationInfo>(
            rows.Select(item => MapQuotation(item, profile.Id, item.ServiceRequest)).ToArray(),
            page.PageNumber, page.PageSize, total);
    }

    public async Task<QuotationInfo> GetMyAsync(
        string userId,
        Guid quotationId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var quotation = await db.Quotations.AsNoTracking()
            .Include(item => item.ServiceRequest).ThenInclude(item => item.Service).ThenInclude(item => item.Category)
            .Where(item => item.Id == quotationId && item.ProfessionalProfileId == profile.Id)
            .SingleOrDefaultAsync(ct)
            ?? throw QuotationExceptions.NotOwned();
        return MapQuotation(quotation, profile.Id, quotation.ServiceRequest);
    }

    public async Task<ProfessionalQuotationSummary> GetSummaryAsync(
        string userId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        var available = await EligibleRequests(userId, profile.Id, now).CountAsync(ct);
        var quotations = db.Quotations.AsNoTracking()
            .Where(item => item.ProfessionalProfileId == profile.Id);
        var quoted = await quotations
            .Select(item => item.ServiceRequestId)
            .Distinct()
            .CountAsync(ct);
        var active = await quotations.CountAsync(item => item.Status == QuotationStatus.Submitted, ct);
        var expired = await quotations.CountAsync(item => item.Status == QuotationStatus.Expired, ct);
        return new ProfessionalQuotationSummary(available, quoted, active, expired);
    }

    private IQueryable<DomainRequest> EligibleRequests(
        string userId,
        Guid professionalProfileId,
        DateTimeOffset now) =>
        db.ServiceRequests
            .Where(request =>
                request.Status == ServiceRequestStatus.Open
                && request.ExpiresAt > now
                && request.Service.IsActive
                && request.Service.Category.IsActive
                && request.CustomerProfile.UserId != userId
                && db.ProfessionalServices.Any(association =>
                    association.ProfessionalProfileId == professionalProfileId
                    && association.ServiceId == request.ServiceId
                    && association.IsActive));

    private static ProfessionalRequestInfo MapRequest(
        DomainRequest request,
        QuotationSummaryInfo? quote) =>
        new(
            request.Id,
            request.ServiceId,
            request.Service.Name,
            request.Service.CategoryId,
            request.Service.Category.Name,
            request.Description,
            request.RequestType.ToString(),
            request.RequiresInspection,
            request.City,
            request.Locality,
            request.State,
            request.PostalCode,
            request.Latitude,
            request.Longitude,
            request.Status.ToString(),
            request.CreatedAt,
            request.ExpiresAt,
            quote is not null,
            quote);

    private static QuotationInfo MapQuotation(
        DomainQuotation quotation,
        Guid professionalProfileId,
        DomainRequest request) =>
        new(
            quotation.Id,
            quotation.ServiceRequestId,
            request.Service.Name,
            request.Description,
            request.City,
            request.Locality,
            request.State,
            request.PostalCode,
            request.Latitude,
            request.Longitude,
            request.CreatedAt,
            request.ExpiresAt,
            request.Service.CategoryId,
            request.Service.Category.Name,
            professionalProfileId,
            quotation.OriginalAmount,
            quotation.Description,
            quotation.Status.ToString(),
            quotation.SubmittedAt,
            quotation.ExpiresAt,
            quotation.CreatedAt,
            quotation.UpdatedAt);
}

internal static class QuotationExceptions
{
    public static QuotationException MissingProfessional() =>
        new("An active professional profile is required.", 403);
    public static QuotationException NotAvailable() =>
        new("The requested service request is not available.", 404);
    public static QuotationException NotEligible() =>
        new("The professional does not provide this service.", 403);
    public static QuotationException Duplicate() =>
        new("An original quotation already exists for this request.", 409);
    public static QuotationException NotOwned() =>
        new("The requested quotation was not found.", 404);
}
