using Microsoft.AspNetCore.Identity;

namespace ServiceHub.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public required string FullName { get; set; }
    public required string NormalizedPhoneNumber { get; set; }
}
