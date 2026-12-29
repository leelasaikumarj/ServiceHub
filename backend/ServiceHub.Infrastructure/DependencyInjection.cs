using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceHub.Infrastructure.Health;
using ServiceHub.Infrastructure.Persistence;
using ServiceHub.Infrastructure.Identity;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Infrastructure.Catalogue;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Infrastructure.ServiceRequests;
using ServiceHub.Application.Quotations;
using ServiceHub.Infrastructure.Quotations;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ServiceHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ServiceHub");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("The 'ServiceHub' connection string is not configured.");
        }

        services.AddDbContext<ServiceHubDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<Microsoft.AspNetCore.Identity.IdentityRole>()
            .AddSignInManager()
            .AddEntityFrameworkStores<ServiceHubDbContext>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IDevelopmentAdminProvisioner, DevelopmentAdminProvisioner>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IProfessionalServices, ProfessionalServices>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IServiceRequests, ServiceRequestService>();
        services.AddScoped<IServiceRequestExpiryProcessor, ServiceRequestExpiryProcessor>();
        services.AddHostedService<ServiceRequestExpiryWorker>();
        services.AddScoped<IProfessionalQuotations, ProfessionalQuotationService>();
        services.AddScoped<ICustomerQuotations, CustomerQuotationService>();
        services.AddScoped<IQuotationExpiryProcessor, QuotationExpiryProcessor>();
        services.AddHostedService<QuotationExpiryWorker>();

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database");

        return services;
    }
}
