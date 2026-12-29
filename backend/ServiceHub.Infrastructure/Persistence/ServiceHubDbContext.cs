using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.Catalogue;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Domain.Quotations;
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
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Quotation> Quotations => Set<Quotation>();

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
        builder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(request => request.Description).HasMaxLength(3000).IsRequired();
            entity.Property(request => request.RequestType).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(request => request.AddressLine).HasMaxLength(500).IsRequired();
            entity.Property(request => request.City).HasMaxLength(100);
            entity.Property(request => request.Locality).HasMaxLength(100);
            entity.Property(request => request.State).HasMaxLength(100);
            entity.Property(request => request.PostalCode).HasMaxLength(6);
            entity.Property(request => request.Landmark).HasMaxLength(250);
            entity.Property(request => request.Latitude).HasPrecision(9, 6);
            entity.Property(request => request.Longitude).HasPrecision(9, 6);
            entity.Property(request => request.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(request => request.RowVersion).IsRowVersion();
            entity.HasIndex(request => new { request.CustomerProfileId, request.CreatedAt });
            entity.HasIndex(request => new { request.Status, request.ExpiresAt });
            entity.HasOne(request => request.CustomerProfile).WithMany()
                .HasForeignKey(request => request.CustomerProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(request => request.Service).WithMany()
                .HasForeignKey(request => request.ServiceId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable("ServiceRequests", table =>
            {
                table.HasCheckConstraint("CK_ServiceRequests_Latitude", "[Latitude] >= -90 AND [Latitude] <= 90");
                table.HasCheckConstraint("CK_ServiceRequests_Longitude", "[Longitude] >= -180 AND [Longitude] <= 180");
                table.HasCheckConstraint("CK_ServiceRequests_RequestType", "[RequestType] IN ('KnownProblem', 'NeedsInspection')");
                table.HasCheckConstraint("CK_ServiceRequests_Status", "[Status] IN ('Open', 'Closed', 'Cancelled')");
            });

            builder.Entity<Quotation>(entity =>
            {
                entity.Property(quotation => quotation.OriginalAmount).HasPrecision(18, 2).IsRequired();
                entity.Property(quotation => quotation.Description).HasMaxLength(2000);
                entity.Property(quotation => quotation.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
                entity.Property(quotation => quotation.RowVersion).IsRowVersion();
                entity.HasIndex(quotation => new { quotation.ProfessionalProfileId, quotation.ServiceRequestId })
                    .IsUnique();
                entity.HasIndex(quotation => new { quotation.Status, quotation.ExpiresAt });
                entity.HasOne(quotation => quotation.ServiceRequest).WithMany(request => request.Quotations)
                    .HasForeignKey(quotation => quotation.ServiceRequestId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(quotation => quotation.ProfessionalProfile).WithMany()
                    .HasForeignKey(quotation => quotation.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("Quotations", table =>
                {
                    table.HasCheckConstraint("CK_Quotations_OriginalAmount", "[OriginalAmount] > 0");
                    table.HasCheckConstraint("CK_Quotations_Status",
                        "[Status] IN ('Submitted','Expired','Cancelled','Rejected')");
                });
            });
        });

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "customer", Name = "Customer", NormalizedName = "CUSTOMER", ConcurrencyStamp = "customer" },
            new IdentityRole { Id = "professional", Name = "Professional", NormalizedName = "PROFESSIONAL", ConcurrencyStamp = "professional" },
            new IdentityRole { Id = "admin", Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "admin" });
    }
}
