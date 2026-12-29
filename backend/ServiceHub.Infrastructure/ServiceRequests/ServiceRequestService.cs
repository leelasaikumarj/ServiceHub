using System.Data;
using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Infrastructure.Persistence;
using DomainServiceRequest = ServiceHub.Domain.ServiceRequests.ServiceRequest;

namespace ServiceHub.Infrastructure.ServiceRequests;

/// <summary>Persists customer-owned requests and applies their state transitions.</summary>
public sealed class ServiceRequestService(ServiceHubDbContext db, TimeProvider timeProvider) : IServiceRequests
{
    /// <inheritdoc />
    public async Task<ServiceRequestInfo> CreateAsync(
        string userId,
        CreateServiceRequestRequest request,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var customerProfileId = await db.CustomerProfiles.AsNoTracking()
            .TagWith("ServiceRequest.Create.ResolveCustomer")
            .Where(profile => profile.UserId == userId)
            .Select(profile => (Guid?)profile.Id)
            .SingleOrDefaultAsync(ct)
            ?? throw Missing();

        var service = await db.Services.AsNoTracking()
            .TagWith("ServiceRequest.Create.ValidateActiveService")
            .Where(item => item.Id == request.ServiceId)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.CategoryId,
                CategoryName = item.Category.Name,
                item.IsActive,
                CategoryIsActive = item.Category.IsActive
            })
            .SingleOrDefaultAsync(ct);

        if (service is null || !service.IsActive || !service.CategoryIsActive)
            throw new ServiceRequestException("The selected service or category does not exist or is inactive.", 400);

        if (!Enum.TryParse<ServiceRequestType>(request.RequestType, ignoreCase: false, out var requestType))
            throw new ServiceRequestException("The request type is not supported.", 400);

        var now = timeProvider.GetUtcNow();
        var entity = DomainServiceRequest.Create(
            Guid.NewGuid(),
            customerProfileId,
            service.Id,
            request.Description,
            requestType,
            request.RequiresInspection!.Value,
            request.AddressLine,
            request.City,
            request.State,
            request.PostalCode,
            request.Landmark,
            request.Latitude!.Value,
            request.Longitude!.Value,
            now,
            request.Locality);

        db.ServiceRequests.Add(entity);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Map(entity, service.Name, service.CategoryId, service.CategoryName);
    }

    /// <inheritdoc />
    public async Task<Page<ServiceRequestInfo>> ListAsync(
        string userId,
        ServiceRequestListQuery query,
        CancellationToken ct)
    {
        ServiceRequestStatus? statusFilter = query.Status is null
            ? null
            : Enum.Parse<ServiceRequestStatus>(query.Status, ignoreCase: false);
        var owned = Owned(userId)
            .TagWith("ServiceRequest.List.OwnedPage")
            .Where(request => statusFilter == null || request.Status == statusFilter)
            .OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id);
        var requests = Project(owned);

        var total = await requests.CountAsync(ct);
        var offset = ((long)query.PageNumber - 1) * query.PageSize;
        var rows = offset >= total
            ? []
            : await requests.Skip((int)offset).Take(query.PageSize).ToListAsync(ct);
        var items = rows.Select(ToInfo).ToArray();

        return new Page<ServiceRequestInfo>(items, query.PageNumber, query.PageSize, total);
    }

    /// <inheritdoc />
    public async Task<ServiceRequestInfo> GetAsync(string userId, Guid id, CancellationToken ct)
    {
        var result = await Project(Owned(userId)
            .AsNoTracking()
            .TagWith("ServiceRequest.Get.Owned")
            .Where(request => request.Id == id))
            .SingleOrDefaultAsync(ct);
        return result is null ? throw Missing() : ToInfo(result);
    }

    /// <inheritdoc />
    public async Task<ServiceRequestInfo> CancelAsync(string userId, Guid id, CancellationToken ct)
    {
        var request = await Owned(userId)
            .TagWith("ServiceRequest.Cancel.Owned")
            .SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw Missing();

        var now = timeProvider.GetUtcNow();
        if (!request.TryCancel(now))
            throw NotOpen();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw NotOpen();
        }

        return await GetAsync(userId, id, ct);
    }

    private IQueryable<DomainServiceRequest> Owned(string userId) =>
        db.ServiceRequests.Where(request => request.CustomerProfile.UserId == userId);

    private static IQueryable<ServiceRequestRow> Project(IQueryable<DomainServiceRequest> requests) =>
        requests.Select(request => new ServiceRequestRow(
            request.Id,
            request.ServiceId,
            request.Service.Name,
            request.Service.CategoryId,
            request.Service.Category.Name,
            request.Description,
            request.RequestType,
            request.RequiresInspection,
            request.AddressLine,
            request.City,
            request.Locality,
            request.State,
            request.PostalCode,
            request.Landmark,
            request.Latitude,
            request.Longitude,
            request.Status,
            request.CreatedAt,
            request.UpdatedAt,
            request.ExpiresAt,
            request.ClosedAt,
            request.CancelledAt));

    private static ServiceRequestInfo Map(DomainServiceRequest request, string serviceName, Guid categoryId, string categoryName) =>
        new(request.Id, request.ServiceId, serviceName, categoryId, categoryName, request.Description,
            request.RequestType.ToString(), request.RequiresInspection, request.AddressLine, request.City, request.Locality,
            request.State, request.PostalCode, request.Landmark, request.Latitude,
            request.Longitude, request.Status.ToString(), request.CreatedAt, request.UpdatedAt, request.ExpiresAt,
            request.ClosedAt, request.CancelledAt);

    private static ServiceRequestException Missing() =>
        new("The requested service request was not found.", 404);

    private static ServiceRequestException NotOpen() =>
        new("Only open service requests can be cancelled.", 409);

    private static ServiceRequestInfo ToInfo(ServiceRequestRow request) =>
        new(request.Id, request.ServiceId, request.ServiceName, request.CategoryId, request.CategoryName,
            request.Description, request.RequestType.ToString(), request.RequiresInspection, request.AddressLine,
            request.City, request.Locality, request.State, request.PostalCode, request.Landmark,
            request.Latitude, request.Longitude, request.Status.ToString(), request.CreatedAt, request.UpdatedAt,
            request.ExpiresAt, request.ClosedAt, request.CancelledAt);

    private sealed record ServiceRequestRow(
        Guid Id,
        Guid ServiceId,
        string ServiceName,
        Guid CategoryId,
        string CategoryName,
        string Description,
        ServiceRequestType RequestType,
        bool RequiresInspection,
        string AddressLine,
        string? City,
        string? Locality,
        string? State,
        string? PostalCode,
        string? Landmark,
        decimal Latitude,
        decimal Longitude,
        ServiceRequestStatus Status,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        DateTimeOffset ExpiresAt,
        DateTimeOffset? ClosedAt,
        DateTimeOffset? CancelledAt);
}
