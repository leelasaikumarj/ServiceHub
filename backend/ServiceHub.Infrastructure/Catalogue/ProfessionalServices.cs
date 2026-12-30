using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using ServiceHub.Application.Catalogue;
using ServiceHub.Domain.Catalogue;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Catalogue;

public sealed class ProfessionalServices(ServiceHubDbContext db) : IProfessionalServices
{
    public async Task<Page<ProfessionalServiceInfo>> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var query = Owned(userId).AsNoTracking()
            .Where(x => (!page.CategoryId.HasValue || x.Service.CategoryId == page.CategoryId) &&
                (!page.ServiceId.HasValue || x.ServiceId == page.ServiceId))
            .OrderBy(x => x.Service.Name).ThenBy(x => x.Id)
            .Select(x => new ProfessionalServiceInfo(x.Id, x.ServiceId, x.Service.CategoryId, x.Service.Name,
                x.Service.Category.Name, x.ExperienceYears, x.Description, x.IsActive,
                x.Service.IsActive && x.Service.Category.IsActive, x.CreatedAt, x.UpdatedAt, x.InspectionFee));
        return await Paging.ReadAsync(query, page, ct);
    }

    public async Task<ProfessionalServiceInfo> AddAsync(string userId, ProfessionalServiceRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var profile = await db.ProfessionalProfiles.SingleOrDefaultAsync(x => x.UserId == userId, ct)
            ?? throw CatalogueService.Missing();
        var service = await db.Services.Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == request.ServiceId, ct);
        if (service is null || !service.IsActive || !service.Category.IsActive)
            throw new CatalogueException("The selected service or category does not exist or is inactive.", 400);
        var now = DateTimeOffset.UtcNow;
        var association = new ProfessionalService { Id = Guid.NewGuid(), ProfessionalProfileId = profile.Id,
            ServiceId = service.Id, Service = service, ExperienceYears = request.ExperienceYears!.Value,
            Description = request.Description?.Trim(), IsActive = true, CreatedAt = now, UpdatedAt = now };
        db.ProfessionalServices.Add(association);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new CatalogueException("This service is already associated with your profile.", 409); }
        await transaction.CommitAsync(ct);
        return Result(association);
    }

    public async Task<ProfessionalServiceInfo> GetAsync(string userId, Guid id, CancellationToken ct) =>
        Result(await FindOwnedAsync(userId, id, ct));

    public async Task<ProfessionalServiceInfo> UpdateAsync(string userId, Guid id, ProfessionalServiceUpdateRequest request, CancellationToken ct)
    {
        var association = await FindOwnedAsync(userId, id, ct);
        association.ExperienceYears = request.ExperienceYears!.Value;
        association.Description = request.Description?.Trim();
        association.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result(association);
    }

    public async Task<ProfessionalServiceInfo> SetStatusAsync(string userId, Guid id, bool active, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var association = await FindOwnedAsync(userId, id, ct);
        if (active && (!association.Service.IsActive || !association.Service.Category.IsActive))
            throw new CatalogueException("The service or its category is inactive.", 400);
        association.IsActive = active;
        association.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Result(association);
    }

    public async Task<ProfessionalServiceInfo> SetInspectionFeeAsync(string userId, Guid id, InspectionFeeRequest request, CancellationToken ct)
    {
        var amount = request.InspectionFee!.Value;
        if (decimal.Round(amount, 2) != amount)
            throw new CatalogueException("The inspection fee may have at most two decimal places.", 400);
        var association = await FindOwnedAsync(userId, id, ct);
        association.InspectionFee = amount;
        association.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result(association);
    }

    private IQueryable<ProfessionalService> Owned(string userId) =>
        db.ProfessionalServices.Where(x => x.ProfessionalProfile.UserId == userId);

    private async Task<ProfessionalService> FindOwnedAsync(string userId, Guid id, CancellationToken ct) =>
        await Owned(userId).Include(x => x.Service).ThenInclude(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw CatalogueService.Missing();

    private static ProfessionalServiceInfo Result(ProfessionalService x) => new(x.Id, x.ServiceId, x.Service.CategoryId,
        x.Service.Name, x.Service.Category.Name, x.ExperienceYears, x.Description, x.IsActive,
        x.Service.IsActive && x.Service.Category.IsActive, x.CreatedAt, x.UpdatedAt, x.InspectionFee);
}
