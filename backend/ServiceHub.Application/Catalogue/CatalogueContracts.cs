using System.ComponentModel.DataAnnotations;

namespace ServiceHub.Application.Catalogue;

public sealed class PageRequest
{
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;
    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
    public Guid? CategoryId { get; init; }
    public Guid? ServiceId { get; init; }
}

public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalRecords);

public sealed class CategoryRequest
{
    [Required, StringLength(100), RegularExpression(@".*\S.*")]
    public string Name { get; init; } = "";
    [StringLength(500)]
    public string? Description { get; init; }
    [StringLength(500), ImageUrl]
    public string? ImageUrl { get; init; }
    public int DisplayOrder { get; init; }
}

public sealed class ServiceRequest
{
    [Required]
    public Guid? CategoryId { get; init; }
    [Required, StringLength(100), RegularExpression(@".*\S.*")]
    public string Name { get; init; } = "";
    [StringLength(1000)]
    public string? Description { get; init; }
    [StringLength(500), Url]
    public string? ImageUrl { get; init; }
    public int DisplayOrder { get; init; }
}

public sealed class StatusRequest
{
    [Required]
    public bool? IsActive { get; init; }
}

public sealed class ProfessionalServiceRequest
{
    [Required]
    public Guid? ServiceId { get; init; }
    [Required, Range(0, 100)]
    public int? ExperienceYears { get; init; }
    [StringLength(1000)]
    public string? Description { get; init; }
}

public sealed class ProfessionalServiceUpdateRequest
{
    [Required, Range(0, 100)]
    public int? ExperienceYears { get; init; }
    [StringLength(1000)]
    public string? Description { get; init; }
}

public sealed class InspectionFeeRequest
{
    [Required, Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? InspectionFee { get; init; }
}

public sealed record CategoryInfo(Guid Id, string Name, string? Description, string? ImageUrl,
    bool IsActive, int DisplayOrder, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record ServiceInfo(Guid Id, Guid CategoryId, string Name, string? Description, string? ImageUrl,
    bool IsActive, int DisplayOrder, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record ProfessionalServiceInfo(Guid Id, Guid ServiceId, Guid CategoryId, string ServiceName,
    string CategoryName, int ExperienceYears, string? Description, bool IsActive, bool CatalogueAvailable,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, decimal? InspectionFee = null);

public sealed class CatalogueException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public interface ICatalogueService
{
    Task<Page<CategoryInfo>> CategoriesAsync(PageRequest page, bool includeInactive, CancellationToken ct);
    Task<CategoryInfo?> CategoryAsync(Guid id, bool includeInactive, CancellationToken ct);
    Task<Page<ServiceInfo>> ServicesAsync(PageRequest page, bool includeInactive, CancellationToken ct);
    Task<ServiceInfo?> ServiceAsync(Guid id, bool includeInactive, CancellationToken ct);
    Task<CategoryInfo> CreateCategoryAsync(CategoryRequest request, CancellationToken ct);
    Task<CategoryInfo> UpdateCategoryAsync(Guid id, CategoryRequest request, CancellationToken ct);
    Task<CategoryInfo> SetCategoryStatusAsync(Guid id, bool active, CancellationToken ct);
    Task<ServiceInfo> CreateServiceAsync(ServiceRequest request, CancellationToken ct);
    Task<ServiceInfo> UpdateServiceAsync(Guid id, ServiceRequest request, CancellationToken ct);
    Task<ServiceInfo> SetServiceStatusAsync(Guid id, bool active, CancellationToken ct);
}

public interface IProfessionalServices
{
    Task<Page<ProfessionalServiceInfo>> ListAsync(string userId, PageRequest page, CancellationToken ct);
    Task<ProfessionalServiceInfo> GetAsync(string userId, Guid id, CancellationToken ct);
    Task<ProfessionalServiceInfo> AddAsync(string userId, ProfessionalServiceRequest request, CancellationToken ct);
    Task<ProfessionalServiceInfo> UpdateAsync(string userId, Guid id, ProfessionalServiceUpdateRequest request, CancellationToken ct);
    Task<ProfessionalServiceInfo> SetInspectionFeeAsync(string userId, Guid id, InspectionFeeRequest request, CancellationToken ct);
    Task<ProfessionalServiceInfo> SetStatusAsync(string userId, Guid id, bool active, CancellationToken ct);
}
