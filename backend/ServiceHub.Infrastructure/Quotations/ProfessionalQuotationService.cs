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
        var owned = ListableRequests(userId, profile.Id, now);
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
            owned = owned.Where(request => query.RequiresInspection.Value
                ? request.RequestType == ServiceRequestType.NeedsInspection
                : request.RequestType == ServiceRequestType.KnownProblem);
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
                .Include(request => request.CustomerProfile)
                .ToListAsync(ct);
        var requestIds = items.Select(request => request.Id).ToArray();
        // One original quotation per professional and request, whatever its current status.
        var submittedQuotes = await db.Quotations.AsNoTracking()
            .Where(quotation =>
                requestIds.Contains(quotation.ServiceRequestId)
                && quotation.ProfessionalProfileId == profile.Id)
            .ToDictionaryAsync(
                quotation => quotation.ServiceRequestId,
                quotation => new QuotationSummaryInfo(
                    quotation.Id,
                    quotation.Status.ToString(),
                    quotation.OriginalAmount,
                    quotation.SubmittedAt,
                    quotation.ExpiresAt),
                ct);
        var customerNames = await CustomerNamesAsync(items.Select(request => request.CustomerProfile.UserId), ct);
        var inspectionFees = await db.ProfessionalServices.AsNoTracking()
            .Where(item => item.ProfessionalProfileId == profile.Id && requestIds.Contains(item.ServiceId))
            .ToDictionaryAsync(item => item.ServiceId, item => item.InspectionFee, ct);
        var ownInspections = await ActiveAssignments().AsNoTracking()
            .Where(assignment => requestIds.Contains(assignment.ServiceRequestId)
                && assignment.ProfessionalProfileId == profile.Id)
            .ToDictionaryAsync(
                assignment => assignment.ServiceRequestId,
                assignment => assignment.InspectionRecord != null ? "Completed" : "Assigned",
                ct);

        return new Page<ProfessionalRequestInfo>(
            items.Select(request => MapRequest(
                request,
                submittedQuotes.GetValueOrDefault(request.Id),
                customerNames[request.CustomerProfile.UserId],
                ownInspections.GetValueOrDefault(request.Id)
                    ?? (request.RequestType == ServiceRequestType.NeedsInspection ? "Available" : "NotApplicable"),
                null,
                null,
                inspectionFees.GetValueOrDefault(request.ServiceId))).ToArray(),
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
            .Include(item => item.CustomerProfile)
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == requestId, ct);
        var assignedToCaller = false;
        if (request is null)
        {
            request = await AssignedRequests(profile.Id, requestId)
                .Include(item => item.Service).ThenInclude(item => item.Category)
                .Include(item => item.CustomerProfile)
                .AsNoTracking()
                .SingleOrDefaultAsync(ct)
                ?? throw QuotationExceptions.NotAvailable();
            assignedToCaller = true;
        }
        var quote = await db.Quotations.AsNoTracking()
            .Where(item => item.ServiceRequestId == requestId
                && item.ProfessionalProfileId == profile.Id)
            .Select(item => new QuotationSummaryInfo(
                item.Id, item.Status.ToString(), item.OriginalAmount,
                item.SubmittedAt, item.ExpiresAt))
            .SingleOrDefaultAsync(ct);
        var customerName = await CustomerNameAsync(request.CustomerProfile.UserId, ct);
        var inspectionCompleted = assignedToCaller && await db.InspectionRecords.AsNoTracking()
            .AnyAsync(record => record.InspectionAssignment.ServiceRequestId == requestId
                && record.InspectionAssignment.ProfessionalProfileId == profile.Id, ct);
        return MapRequest(
            request,
            quote,
            customerName,
            assignedToCaller ? inspectionCompleted ? "Completed" : "Assigned" :
                request.RequestType == ServiceRequestType.NeedsInspection ? "Available" : "NotApplicable",
            assignedToCaller ? request.AddressLine : null,
            assignedToCaller ? request.Landmark : null,
            await db.ProfessionalServices.AsNoTracking()
                .Where(item => item.ProfessionalProfileId == profile.Id && item.ServiceId == request.ServiceId)
                .Select(item => item.InspectionFee)
                .SingleOrDefaultAsync(ct));
    }

    public async Task<ProfessionalRequestInfo> AcceptInspectionAsync(
        string userId,
        Guid requestId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var lockedRequest = await db.ServiceRequests
                .FromSqlInterpolated($"SELECT * FROM [dbo].[ServiceRequests] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {requestId}")
                .SingleOrDefaultAsync(ct);
            if (lockedRequest is null)
                throw QuotationExceptions.NotAvailable();

            var request = await BaseEligibleRequests(userId, profile.Id, now)
                .Where(item => item.Id == requestId && item.RequestType == ServiceRequestType.NeedsInspection)
                .SingleOrDefaultAsync(ct)
                ?? throw QuotationExceptions.NotAvailable();

            var rejectedAssignments = await db.InspectionAssignments
                .Where(assignment => assignment.ServiceRequestId == requestId
                    && assignment.Status == InspectionAssignmentStatus.Assigned
                    && db.Quotations.Any(quotation =>
                        quotation.ServiceRequestId == requestId
                        && quotation.ProfessionalProfileId == assignment.ProfessionalProfileId
                        && quotation.Status == QuotationStatus.Rejected))
                .ToListAsync(ct);
            foreach (var assignment in rejectedAssignments)
                assignment.Release(now);
            if (rejectedAssignments.Count > 0)
                await db.SaveChangesAsync(ct);

            if (await db.InspectionAssignments.AnyAsync(assignment =>
                    assignment.ServiceRequestId == requestId
                    && assignment.Status == InspectionAssignmentStatus.Assigned, ct))
                throw QuotationExceptions.InspectionAlreadyAssigned();

            db.InspectionAssignments.Add(InspectionAssignment.Create(
                Guid.NewGuid(), requestId, profile.Id, now));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            throw QuotationExceptions.InspectionAlreadyAssigned();
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            throw QuotationExceptions.InspectionAlreadyAssigned();
        }

        return await GetAvailableAsync(userId, requestId, ct);
    }

    public async Task<ProfessionalRequestInfo> CompleteInspectionAsync(
        string userId,
        Guid requestId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        var assignment = await ActiveAssignments()
            .Where(item => item.ServiceRequestId == requestId && item.ProfessionalProfileId == profile.Id)
            .Include(item => item.InspectionRecord)
            .SingleOrDefaultAsync(ct)
            ?? throw QuotationExceptions.NotOwned();
        if (assignment.InspectionRecord is not null)
            throw QuotationExceptions.InspectionAlreadyCompleted();

        db.InspectionRecords.Add(InspectionRecord.Create(
            Guid.NewGuid(), assignment.Id, userId, now));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw QuotationExceptions.InspectionAlreadyCompleted();
        }

        return await GetAvailableAsync(userId, requestId, ct);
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

        InspectionAssignment? inspectionAssignment = null;
        if (serviceRequest.RequestType == ServiceRequestType.NeedsInspection)
        {
            inspectionAssignment = await ActiveAssignments()
                .Where(item => item.ServiceRequestId == serviceRequest.Id
                    && item.ProfessionalProfileId == profile.Id)
                .Include(item => item.InspectionRecord)
                .SingleOrDefaultAsync(ct)
                ?? throw QuotationExceptions.InspectionNotAssigned();
            if (inspectionAssignment.InspectionRecord is null)
                throw QuotationExceptions.InspectionNotCompleted();
        }

        var association = await db.ProfessionalServices.AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.ProfessionalProfileId == profile.Id
                && item.ServiceId == serviceRequest.ServiceId
                && item.IsActive,
                ct);
        if (association is null)
            throw QuotationExceptions.NotEligible();

        bool? inspectionIsPaid = null;
        decimal? inspectionFeeSnapshot = null;
        if (serviceRequest.RequestType == ServiceRequestType.NeedsInspection)
        {
            if (!request.InspectionIsPaid.HasValue)
                throw new QuotationException("Select whether the inspection is paid.", 400);
            inspectionIsPaid = request.InspectionIsPaid.Value;
            if (inspectionIsPaid == true && association.InspectionFee is null)
                throw new QuotationException("Configure an inspection fee for this service before offering a paid inspection.", 409);
            inspectionFeeSnapshot = inspectionIsPaid == true ? association.InspectionFee : 0m;
        }
        else if (request.InspectionIsPaid == true)
        {
            throw new QuotationException("A direct service request cannot include a paid inspection.", 400);
        }

        if (serviceRequest.Quotations.Any(item => item.ProfessionalProfileId == profile.Id))
            throw QuotationExceptions.Duplicate();

        var expiry = now.AddDays(7);
        var quotation = DomainQuotation.Create(
            Guid.NewGuid(),
            serviceRequest.Id,
            profile.Id,
            request.Amount!.Value,
            request.Description,
            expiry,
            now,
            inspectionIsPaid,
            inspectionFeeSnapshot);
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
        var customerName = await CustomerNameAsync(serviceRequest.CustomerProfile.UserId, ct);
        var inspectionInfo = inspectionAssignment is null
            ? null
            : new QuotationInspectionInfo(
                "Completed", serviceRequest.AddressLine, serviceRequest.Landmark);
        return MapQuotation(quotation, profile.Id, customerName, inspectionInfo);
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
            .OrderByDescending(item => item.InspectionPayment!.Status == InspectionPaymentStatus.AwaitingConfirmation)
            .ThenByDescending(item => item.SubmittedAt)
            .ThenByDescending(item => item.Id);
        var total = await query.CountAsync(ct);
        var offset = ((long)page.PageNumber - 1) * page.PageSize;
        var rows = offset >= total
            ? []
            : await query.Skip((int)offset).Take(page.PageSize)
                .Include(item => item.InspectionPayment)
                .Include(item => item.ServiceRequest).ThenInclude(item => item.Service).ThenInclude(item => item.Category)
                .Include(item => item.ServiceRequest).ThenInclude(item => item.CustomerProfile)
                .ToListAsync(ct);
        var customerNames = await CustomerNamesAsync(rows.Select(item => item.ServiceRequest.CustomerProfile.UserId), ct);
        var inspections = await QuotationInspectionsAsync(
            rows.Select(item => item.ServiceRequestId), profile.Id, ct);
        return new Page<QuotationInfo>(
            rows.Select(item => MapQuotation(
                item,
                profile.Id,
                customerNames[item.ServiceRequest.CustomerProfile.UserId],
                inspections.GetValueOrDefault(item.ServiceRequestId))).ToArray(),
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
            .Include(item => item.InspectionPayment)
            .Include(item => item.ServiceRequest).ThenInclude(item => item.Service).ThenInclude(item => item.Category)
            .Include(item => item.ServiceRequest).ThenInclude(item => item.CustomerProfile)
            .Where(item => item.Id == quotationId && item.ProfessionalProfileId == profile.Id)
            .SingleOrDefaultAsync(ct)
            ?? throw QuotationExceptions.NotOwned();
        var customerName = await CustomerNameAsync(quotation.ServiceRequest.CustomerProfile.UserId, ct);
        var inspection = (await QuotationInspectionsAsync(
            [quotation.ServiceRequestId], profile.Id, ct)).GetValueOrDefault(quotation.ServiceRequestId);
        return MapQuotation(quotation, profile.Id, customerName, inspection);
    }

    public async Task<ProfessionalQuotationSummary> GetSummaryAsync(
        string userId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var now = timeProvider.GetUtcNow();
        var available = await ListableRequests(userId, profile.Id, now).CountAsync(ct);
        var quotations = db.Quotations.AsNoTracking()
            .Where(item => item.ProfessionalProfileId == profile.Id);
        var quoted = await quotations
            .Select(item => item.ServiceRequestId)
            .Distinct()
            .CountAsync(ct);
        var active = await quotations.CountAsync(item => item.Status == QuotationStatus.Submitted, ct);
        var expired = await quotations.CountAsync(item => item.Status == QuotationStatus.Expired, ct);
        var awaitingConfirmation = await quotations.CountAsync(
            item => item.InspectionPayment!.Status == InspectionPaymentStatus.AwaitingConfirmation, ct);
        return new ProfessionalQuotationSummary(available, quoted, active, expired, awaitingConfirmation);
    }

    public async Task<QuotationInfo> ConfirmInspectionPaymentAsync(
        string userId,
        Guid quotationId,
        CancellationToken ct)
    {
        var profile = await db.ProfessionalProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, ct)
            ?? throw QuotationExceptions.MissingProfessional();
        var quotation = await db.Quotations
            .Include(item => item.InspectionPayment)
            .SingleOrDefaultAsync(item => item.Id == quotationId && item.ProfessionalProfileId == profile.Id, ct)
            ?? throw QuotationExceptions.NotOwned();
        if (quotation.InspectionPayment?.TryConfirmReceipt(userId, timeProvider.GetUtcNow()) != true)
            throw QuotationExceptions.NoPaymentToConfirm();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw QuotationExceptions.NoPaymentToConfirm();
        }

        db.ChangeTracker.Clear();
        return await GetMyAsync(userId, quotationId, ct);
    }

    private IQueryable<DomainRequest> BaseEligibleRequests(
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

    private IQueryable<DomainRequest> EligibleRequests(
        string userId,
        Guid professionalProfileId,
        DateTimeOffset now) =>
        BaseEligibleRequests(userId, professionalProfileId, now)
            .Where(request => request.RequestType != ServiceRequestType.NeedsInspection
                || (!ActiveAssignments().Any(assignment => assignment.ServiceRequestId == request.Id)
                    && !db.Quotations.Any(quotation =>
                        quotation.ServiceRequestId == request.Id
                        && quotation.ProfessionalProfileId == professionalProfileId)));

    // Unlike EligibleRequests, keeps the caller's own assigned inspections so they can return to them.
    private IQueryable<DomainRequest> ListableRequests(
        string userId,
        Guid professionalProfileId,
        DateTimeOffset now) =>
        BaseEligibleRequests(userId, professionalProfileId, now)
            .Where(request => request.RequestType != ServiceRequestType.NeedsInspection
                || ActiveAssignments().Any(assignment =>
                    assignment.ServiceRequestId == request.Id
                    && assignment.ProfessionalProfileId == professionalProfileId)
                || (!ActiveAssignments().Any(assignment => assignment.ServiceRequestId == request.Id)
                    && !db.Quotations.Any(quotation =>
                        quotation.ServiceRequestId == request.Id
                        && quotation.ProfessionalProfileId == professionalProfileId)));

    private IQueryable<InspectionAssignment> ActiveAssignments() =>
        db.InspectionAssignments.Where(assignment =>
            assignment.Status == InspectionAssignmentStatus.Assigned
            && !db.Quotations.Any(quotation =>
                quotation.ServiceRequestId == assignment.ServiceRequestId
                && quotation.ProfessionalProfileId == assignment.ProfessionalProfileId
                && quotation.Status == QuotationStatus.Rejected));

    private IQueryable<DomainRequest> AssignedRequests(Guid professionalProfileId, Guid requestId) =>
        db.ServiceRequests.Where(request =>
            request.Id == requestId
            && request.RequestType == ServiceRequestType.NeedsInspection
            && request.Status == ServiceRequestStatus.Open
            && ActiveAssignments().Any(assignment =>
                assignment.ServiceRequestId == request.Id
                && assignment.ProfessionalProfileId == professionalProfileId));

    private async Task<Dictionary<string, string>> CustomerNamesAsync(
        IEnumerable<string> userIds,
        CancellationToken ct)
    {
        var ids = userIds.Distinct().ToArray();
        return await db.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName, ct);
    }

    private async Task<string> CustomerNameAsync(string userId, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.FullName)
            .SingleAsync(ct);

    private async Task<Dictionary<Guid, QuotationInspectionInfo>> QuotationInspectionsAsync(
        IEnumerable<Guid> serviceRequestIds,
        Guid professionalProfileId,
        CancellationToken ct)
    {
        var ids = serviceRequestIds.Distinct().ToArray();
        var rows = await db.InspectionAssignments.AsNoTracking()
            .Where(assignment => ids.Contains(assignment.ServiceRequestId)
                && assignment.ProfessionalProfileId == professionalProfileId)
            .Select(assignment => new
            {
                assignment.ServiceRequestId,
                assignment.Status,
                HasRejectedQuotation = db.Quotations.Any(quotation =>
                    quotation.ServiceRequestId == assignment.ServiceRequestId
                    && quotation.ProfessionalProfileId == assignment.ProfessionalProfileId
                    && quotation.Status == QuotationStatus.Rejected),
                IsCompleted = assignment.InspectionRecord != null,
                assignment.ServiceRequest.AddressLine,
                assignment.ServiceRequest.Landmark
            })
            .ToListAsync(ct);
        return rows.ToDictionary(
            row => row.ServiceRequestId,
            row => new QuotationInspectionInfo(
                row.Status == InspectionAssignmentStatus.Released || row.HasRejectedQuotation
                    ? "Released"
                    : row.IsCompleted ? "Completed" : "Assigned",
                row.Status == InspectionAssignmentStatus.Assigned && !row.HasRejectedQuotation
                    ? row.AddressLine
                    : null,
                row.Status == InspectionAssignmentStatus.Assigned && !row.HasRejectedQuotation
                    ? row.Landmark
                    : null));
    }

    private static ProfessionalRequestInfo MapRequest(
        DomainRequest request,
        QuotationSummaryInfo? quote,
        string customerDisplayName,
        string inspectionAssignmentStatus,
        string? addressLine,
        string? landmark,
        decimal? configuredInspectionFee) =>
        new(
            request.Id,
            request.ServiceId,
            request.Service.Name,
            request.Service.CategoryId,
            request.Service.Category.Name,
            request.Description,
            request.RequestType.ToString(),
            request.RequestType == ServiceRequestType.NeedsInspection,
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
            quote,
            customerDisplayName,
            request.CustomerProfileId,
            inspectionAssignmentStatus,
            addressLine,
            landmark,
            configuredInspectionFee);

    private static QuotationInfo MapQuotation(
        DomainQuotation quotation,
        Guid professionalProfileId,
        string customerDisplayName,
        QuotationInspectionInfo? inspection) =>
        new(
            quotation.Id,
            quotation.ServiceRequestId,
            quotation.ServiceRequest.Service.Name,
            quotation.ServiceRequest.Description,
            quotation.ServiceRequest.City,
            quotation.ServiceRequest.Locality,
            quotation.ServiceRequest.State,
            quotation.ServiceRequest.PostalCode,
            quotation.ServiceRequest.Latitude,
            quotation.ServiceRequest.Longitude,
            quotation.ServiceRequest.CreatedAt,
            quotation.ServiceRequest.ExpiresAt,
            quotation.ServiceRequest.Service.CategoryId,
            quotation.ServiceRequest.Service.Category.Name,
            professionalProfileId,
            quotation.OriginalAmount,
            quotation.Description,
            quotation.Status.ToString(),
            quotation.SubmittedAt,
            quotation.ExpiresAt,
            quotation.CreatedAt,
            quotation.UpdatedAt,
            quotation.InspectionIsPaid,
            quotation.InspectionFeeSnapshot,
            quotation.ServiceRequest.RequestType.ToString(),
            customerDisplayName,
            quotation.ServiceRequest.CustomerProfileId,
            inspection?.AssignmentStatus ?? "NotApplicable",
            inspection?.AddressLine,
            inspection?.Landmark,
            QuotationSettlement.Map(
                quotation.Status, quotation.DecidedAt, quotation.AgreedAmount,
                quotation.InspectionCreditAmount, quotation.InspectionPayment));

    private sealed record QuotationInspectionInfo(
        string AssignmentStatus,
        string? AddressLine,
        string? Landmark);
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
    public static QuotationException InspectionAlreadyAssigned() =>
        new("Another professional has already accepted this inspection.", 409);
    public static QuotationException InspectionNotAssigned() =>
        new("Accept this inspection before submitting a repair quotation.", 409);
    public static QuotationException InspectionNotCompleted() =>
        new("Record the inspection as completed before submitting a repair quotation.", 409);
    public static QuotationException InspectionAlreadyCompleted() =>
        new("The inspection has already been recorded as complete.", 409);
    public static QuotationException NoPaymentToConfirm() =>
        new("There is no reported inspection payment awaiting your confirmation.", 409);
}
