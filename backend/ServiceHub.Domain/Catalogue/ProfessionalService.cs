using ServiceHub.Domain.Profiles;

namespace ServiceHub.Domain.Catalogue;

public sealed class ProfessionalService
{
    public Guid Id { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public ProfessionalProfile ProfessionalProfile { get; set; } = null!;
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public int ExperienceYears { get; set; }
    public decimal? InspectionFee { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
