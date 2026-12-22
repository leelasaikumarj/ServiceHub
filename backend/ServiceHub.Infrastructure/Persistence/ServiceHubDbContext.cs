using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using ServiceHub.Domain.Profiles;
using ServiceHub.Infrastructure.Identity;

namespace ServiceHub.Infrastructure.Persistence;

public sealed class ServiceHubDbContext : IdentityDbContext<ApplicationUser>
{
    public ServiceHubDbContext(DbContextOptions<ServiceHubDbContext> options)
        : base(options)
    {
    }

    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<ProfessionalProfile> ProfessionalProfiles => Set<ProfessionalProfile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName).HasMaxLength(200).IsRequired();
            entity.Property(user => user.NormalizedPhoneNumber).HasMaxLength(32).IsRequired();
            entity.HasIndex(user => user.NormalizedPhoneNumber).IsUnique();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
        });

        builder.Entity<CustomerProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.HasIndex(profile => profile.UserId).IsUnique();
            entity.HasOne<ApplicationUser>().WithOne().HasForeignKey<CustomerProfile>(profile => profile.UserId);
        });

        builder.Entity<ProfessionalProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.HasIndex(profile => profile.UserId).IsUnique();
            entity.HasOne<ApplicationUser>().WithOne().HasForeignKey<ProfessionalProfile>(profile => profile.UserId);
        });

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "customer", Name = "Customer", NormalizedName = "CUSTOMER", ConcurrencyStamp = "customer" },
            new IdentityRole { Id = "professional", Name = "Professional", NormalizedName = "PROFESSIONAL", ConcurrencyStamp = "professional" },
            new IdentityRole { Id = "admin", Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "admin" });
    }
}
