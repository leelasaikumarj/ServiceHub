using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.Catalogue;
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
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ProfessionalService> ProfessionalServices => Set<ProfessionalService>();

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

        builder.Entity<ServiceCategory>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(100).UseCollation("Latin1_General_100_CI_AS").IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.ImageUrl).HasMaxLength(500);
            entity.HasIndex(x => x.Name).IsUnique();
        });
        builder.Entity<Service>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(100).UseCollation("Latin1_General_100_CI_AS").IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.ImageUrl).HasMaxLength(500);
            entity.HasIndex(x => new { x.CategoryId, x.Name }).IsUnique();
            entity.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ProfessionalService>(entity =>
        {
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.HasIndex(x => new { x.ProfessionalProfileId, x.ServiceId }).IsUnique();
            entity.HasOne(x => x.ProfessionalProfile).WithMany().HasForeignKey(x => x.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_ProfessionalServices_ExperienceYears", "[ExperienceYears] >= 0 AND [ExperienceYears] <= 100"));
        });

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "customer", Name = "Customer", NormalizedName = "CUSTOMER", ConcurrencyStamp = "customer" },
            new IdentityRole { Id = "professional", Name = "Professional", NormalizedName = "PROFESSIONAL", ConcurrencyStamp = "professional" },
            new IdentityRole { Id = "admin", Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "admin" });
    }
}
