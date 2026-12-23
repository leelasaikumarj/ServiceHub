using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using ServiceHub.Application.Catalogue;
using ServiceHub.Domain.Catalogue;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Catalogue;

public sealed class CatalogueService(ServiceHubDbContext db) : ICatalogueService
{
    public async Task<Page<CategoryInfo>> CategoriesAsync(PageRequest page, bool includeInactive, CancellationToken ct)
    {
        var query = db.ServiceCategories.AsNoTracking().Where(x => includeInactive || x.IsActive)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new CategoryInfo(x.Id, x.Name, x.Description, x.ImageUrl, x.IsActive, x.DisplayOrder, x.CreatedAt, x.UpdatedAt));
        return await Paging.ReadAsync(query, page, ct);
    }

    public async Task<CategoryInfo?> CategoryAsync(Guid id, bool includeInactive, CancellationToken ct) =>
        await db.ServiceCategories.AsNoTracking().Where(x => x.Id == id && (includeInactive || x.IsActive))
            .Select(x => new CategoryInfo(x.Id, x.Name, x.Description, x.ImageUrl, x.IsActive, x.DisplayOrder, x.CreatedAt, x.UpdatedAt))
            .SingleOrDefaultAsync(ct);

    public async Task<Page<ServiceInfo>> ServicesAsync(PageRequest page, bool includeInactive, CancellationToken ct)
    {
        var query = db.Services.AsNoTracking()
            .Where(x => (includeInactive || (x.IsActive && x.Category.IsActive)) &&
                (!page.CategoryId.HasValue || x.CategoryId == page.CategoryId))
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new ServiceInfo(x.Id, x.CategoryId, x.Name, x.Description, x.ImageUrl,
                x.IsActive, x.DisplayOrder, x.CreatedAt, x.UpdatedAt));
        return await Paging.ReadAsync(query, page, ct);
    }

    public async Task<ServiceInfo?> ServiceAsync(Guid id, bool includeInactive, CancellationToken ct) =>
        await db.Services.AsNoTracking()
            .Where(x => x.Id == id && (includeInactive || (x.IsActive && x.Category.IsActive)))
            .Select(x => new ServiceInfo(x.Id, x.CategoryId, x.Name, x.Description, x.ImageUrl,
                x.IsActive, x.DisplayOrder, x.CreatedAt, x.UpdatedAt))
            .SingleOrDefaultAsync(ct);

    public async Task<CategoryInfo> CreateCategoryAsync(CategoryRequest request, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var category = new ServiceCategory { Id = Guid.NewGuid(), Name = request.Name.Trim(), Description = request.Description?.Trim(),
            ImageUrl = request.ImageUrl?.Trim(), DisplayOrder = request.DisplayOrder, IsActive = true, CreatedAt = now, UpdatedAt = now };
        db.ServiceCategories.Add(category);
        await SaveAsync("A category with this name already exists.", ct);
        return Category(category);
    }

    public async Task<CategoryInfo> UpdateCategoryAsync(Guid id, CategoryRequest request, CancellationToken ct)
    {
        var category = await db.ServiceCategories.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        category.Name = request.Name.Trim();
        category.Description = request.Description?.Trim();
        category.ImageUrl = request.ImageUrl?.Trim();
        category.DisplayOrder = request.DisplayOrder;
        category.UpdatedAt = DateTimeOffset.UtcNow;
        await SaveAsync("A category with this name already exists.", ct);
        return Category(category);
    }

    public async Task<CategoryInfo> SetCategoryStatusAsync(Guid id, bool active, CancellationToken ct)
    {
        var category = await db.ServiceCategories.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        category.IsActive = active;
        category.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Category(category);
    }

    public async Task<ServiceInfo> CreateServiceAsync(ServiceRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var categoryId = request.CategoryId!.Value;
        await RequireActiveCategoryAsync(categoryId, ct);
        var now = DateTimeOffset.UtcNow;
        var service = new Service { Id = Guid.NewGuid(), CategoryId = categoryId, Name = request.Name.Trim(),
            Description = request.Description?.Trim(), ImageUrl = request.ImageUrl?.Trim(), DisplayOrder = request.DisplayOrder,
            IsActive = true, CreatedAt = now, UpdatedAt = now };
        db.Services.Add(service);
        await SaveAsync("A service with this name already exists in this category.", ct);
        await transaction.CommitAsync(ct);
        return ServiceResult(service);
    }

    public async Task<ServiceInfo> UpdateServiceAsync(Guid id, ServiceRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var service = await db.Services.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        if (service.CategoryId != request.CategoryId!.Value)
            await RequireActiveCategoryAsync(request.CategoryId.Value, ct);
        service.CategoryId = request.CategoryId.Value;
        service.Name = request.Name.Trim();
        service.Description = request.Description?.Trim();
        service.ImageUrl = request.ImageUrl?.Trim();
        service.DisplayOrder = request.DisplayOrder;
        service.UpdatedAt = DateTimeOffset.UtcNow;
        await SaveAsync("A service with this name already exists in this category.", ct);
        await transaction.CommitAsync(ct);
        return ServiceResult(service);
    }

    public async Task<ServiceInfo> SetServiceStatusAsync(Guid id, bool active, CancellationToken ct)
    {
        var service = await db.Services.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        service.IsActive = active;
        service.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return ServiceResult(service);
    }

    private async Task RequireActiveCategoryAsync(Guid categoryId, CancellationToken ct)
    {
        if (!await db.ServiceCategories.AnyAsync(x => x.Id == categoryId && x.IsActive, ct))
            throw new CatalogueException("The selected category does not exist or is inactive.", 400);
    }

    private async Task SaveAsync(string duplicateMessage, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new CatalogueException(duplicateMessage, 409); }
    }

    internal static CatalogueException Missing() => new("The requested resource was not found.", 404);
    private static CategoryInfo Category(ServiceCategory x) => new(x.Id, x.Name, x.Description, x.ImageUrl,
        x.IsActive, x.DisplayOrder, x.CreatedAt, x.UpdatedAt);
    private static ServiceInfo ServiceResult(Service x) => new(x.Id, x.CategoryId, x.Name, x.Description, x.ImageUrl,
        x.IsActive, x.DisplayOrder, x.CreatedAt, x.UpdatedAt);
}

internal static class Paging
{
    public static async Task<Page<T>> ReadAsync<T>(IQueryable<T> query, PageRequest page, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var offset = ((long)page.PageNumber - 1) * page.PageSize;
        var items = offset >= total ? [] : await query.Skip((int)offset).Take(page.PageSize).ToListAsync(ct);
        return new Page<T>(items, page.PageNumber, page.PageSize, total);
    }
}
