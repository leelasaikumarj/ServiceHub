using Microsoft.EntityFrameworkCore;

namespace ServiceHub.Infrastructure.Persistence;

public sealed class ServiceHubDbContext : DbContext
{
    public ServiceHubDbContext(DbContextOptions<ServiceHubDbContext> options)
        : base(options)
    {
    }
}
