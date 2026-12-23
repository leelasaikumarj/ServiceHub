namespace ServiceHub.Domain.Catalogue;

public sealed class Service
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public ServiceCategory Category { get; set; } = null!;
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
