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
    public DbSet<InspectionAssignment> InspectionAssignments => Set<InspectionAssignment>();
    public DbSet<InspectionRecord> InspectionRecords => Set<InspectionRecord>();
    public DbSet<InspectionPayment> InspectionPayments => Set<InspectionPayment>();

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
            entity.Property(x => x.InspectionFee).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.ProfessionalProfileId, x.ServiceId }).IsUnique();
            entity.HasOne(x => x.ProfessionalProfile).WithMany().HasForeignKey(x => x.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_ProfessionalServices_ExperienceYears", "[ExperienceYears] >= 0 AND [ExperienceYears] <= 100");
                table.HasCheckConstraint("CK_ProfessionalServices_InspectionFee", "[InspectionFee] IS NULL OR [InspectionFee] >= 0");
            });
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
                entity.Property(quotation => quotation.InspectionFeeSnapshot).HasPrecision(18, 2);
                entity.Property(quotation => quotation.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
                entity.Property(quotation => quotation.RowVersion).IsRowVersion();
                entity.HasIndex(quotation => new { quotation.ProfessionalProfileId, quotation.ServiceRequestId })
                    .IsUnique();
                entity.HasIndex(quotation => new { quotation.Status, quotation.ExpiresAt });
                entity.HasIndex(quotation => quotation.ServiceRequestId);
                entity.HasIndex(quotation => quotation.ServiceRequestId, "UX_Quotations_AcceptedPerRequest")
                    .IsUnique()
                    .HasFilter("[Status] = 'Accepted'");
                entity.Property(quotation => quotation.AgreedAmount).HasPrecision(18, 2);
                entity.Property(quotation => quotation.InspectionCreditAmount).HasPrecision(18, 2);
                entity.Property(quotation => quotation.DecidedByUserId).HasMaxLength(450);
                entity.HasOne<ApplicationUser>().WithMany()
                    .HasForeignKey(quotation => quotation.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(quotation => quotation.ServiceRequest).WithMany(request => request.Quotations)
                    .HasForeignKey(quotation => quotation.ServiceRequestId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(quotation => quotation.ProfessionalProfile).WithMany()
                    .HasForeignKey(quotation => quotation.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("Quotations", table =>
                {
                    table.HasCheckConstraint("CK_Quotations_OriginalAmount", "[OriginalAmount] > 0");
                    table.HasCheckConstraint("CK_Quotations_Status",
                        "[Status] IN ('Submitted','Accepted','Expired','Cancelled','Rejected')");
                    table.HasCheckConstraint("CK_Quotations_InspectionFee",
                        "([InspectionIsPaid] IS NULL AND [InspectionFeeSnapshot] IS NULL) OR " +
                        "([InspectionIsPaid] IS NOT NULL AND [InspectionFeeSnapshot] IS NOT NULL AND " +
                        "(([InspectionIsPaid] = 0 AND [InspectionFeeSnapshot] = 0) OR " +
                        "([InspectionIsPaid] = 1 AND [InspectionFeeSnapshot] >= 0)))");
                });
            });

            builder.Entity<InspectionAssignment>(entity =>
            {
                entity.Property(assignment => assignment.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
                entity.HasIndex(assignment => assignment.ServiceRequestId)
                    .IsUnique()
                    .HasFilter("[Status] = 'Assigned'");
                entity.HasIndex(assignment => new { assignment.ProfessionalProfileId, assignment.Status });
                entity.HasOne(assignment => assignment.ServiceRequest).WithMany(request => request.InspectionAssignments)
                    .HasForeignKey(assignment => assignment.ServiceRequestId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(assignment => assignment.ProfessionalProfile).WithMany()
                    .HasForeignKey(assignment => assignment.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);
                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_InspectionAssignments_Status", "[Status] IN ('Assigned','Released')"));
            });

            builder.Entity<InspectionPayment>(entity =>
            {
                entity.Property(payment => payment.Amount).HasPrecision(18, 2);
                entity.Property(payment => payment.Reason).HasConversion<string>().HasMaxLength(20).IsRequired();
                entity.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
                entity.Property(payment => payment.CustomerUserId).HasMaxLength(450);
                entity.Property(payment => payment.ConfirmedByUserId).HasMaxLength(450);
                entity.Property(payment => payment.RowVersion).IsRowVersion();
                entity.HasIndex(payment => payment.QuotationId).IsUnique();
                entity.HasOne<Quotation>().WithOne(quotation => quotation.InspectionPayment)
                    .HasForeignKey<InspectionPayment>(payment => payment.QuotationId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany()
                    .HasForeignKey(payment => payment.CustomerUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany()
                    .HasForeignKey(payment => payment.ConfirmedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("InspectionPayments", table =>
                {
                    table.HasCheckConstraint("CK_InspectionPayments_Amount", "[Amount] > 0");
                    table.HasCheckConstraint("CK_InspectionPayments_Reason", "[Reason] IN ('DecideLater','Rejected')");
                    table.HasCheckConstraint("CK_InspectionPayments_Status",
                        "[Status] IN ('Due','AwaitingConfirmation','Paid')");
                });
            });

            builder.Entity<InspectionRecord>(entity =>
            {
                entity.Property(record => record.CompletedByUserId).HasMaxLength(450).IsRequired();
                entity.HasIndex(record => record.InspectionAssignmentId).IsUnique();
                entity.HasOne(record => record.InspectionAssignment).WithOne(assignment => assignment.InspectionRecord)
                    .HasForeignKey<InspectionRecord>(record => record.InspectionAssignmentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ApplicationUser>().WithMany()
                    .HasForeignKey(record => record.CompletedByUserId).OnDelete(DeleteBehavior.Restrict);
            });
        });

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "customer", Name = "Customer", NormalizedName = "CUSTOMER", ConcurrencyStamp = "customer" },
            new IdentityRole { Id = "professional", Name = "Professional", NormalizedName = "PROFESSIONAL", ConcurrencyStamp = "professional" },
            new IdentityRole { Id = "admin", Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "admin" });
    }
}
