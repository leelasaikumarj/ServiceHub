namespace ServiceHub.Domain.Profiles;

public sealed class ProfessionalProfile
{
    public Guid Id { get; set; }
    public required string UserId { get; set; }
    public bool IsVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
