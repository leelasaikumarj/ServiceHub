using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServiceHub.Infrastructure;
using ServiceHub.Infrastructure.Identity;

namespace ServiceHub.IntegrationTests;

public sealed class DevelopmentAdminProvisionerTests
{
    [Theory]
    [InlineData("Admin:Email")]
    [InlineData("Admin:Password")]
    [InlineData("Admin:FullName")]
    [InlineData("Admin:PhoneNumber")]
    public async Task MissingSettingFailsBeforeIdentityOrDatabaseAccess(string missingKey)
    {
        var settings = ValidSettings();
        settings.Remove(missingKey);
        var store = new ReadOnlyUserStore(false);
        await using var provider = CreateProvider(settings, store);
        await using var scope = provider.CreateAsyncScope();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDevelopmentAdminProvisioner>().ProvisionAsync(CancellationToken.None));

        Assert.Contains(missingKey, exception.Message);
        Assert.Equal(0, store.Lookups);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public async Task ExistingNonAdminIsNotPromoted()
    {
        var store = new ReadOnlyUserStore(false);
        await using var provider = CreateProvider(ValidSettings(), store);
        await using var scope = provider.CreateAsyncScope();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDevelopmentAdminProvisioner>().ProvisionAsync(CancellationToken.None));

        Assert.Contains("will not be promoted", exception.Message);
        Assert.Equal(1, store.Lookups);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public async Task ExistingAdminIsNotModified()
    {
        var store = new ReadOnlyUserStore(true);
        await using var provider = CreateProvider(ValidSettings(), store);
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IDevelopmentAdminProvisioner>().ProvisionAsync(CancellationToken.None);

        Assert.Equal(1, store.Lookups);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public async Task ProductionStartupDoesNotInvokeProvisioning()
    {
        var provisioner = new FakeDevelopmentAdminProvisioner();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-audience");
            builder.UseSetting("Jwt:ExpiryMinutes", "15");
            builder.UseSetting("ConnectionStrings:ServiceHub", "Server=localhost;Database=ServiceHub;Integrated Security=True");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDevelopmentAdminProvisioner>();
                services.AddSingleton<IDevelopmentAdminProvisioner>(provisioner);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, provisioner.Calls);
    }

    private static Dictionary<string, string?> ValidSettings() => new()
    {
        ["ConnectionStrings:ServiceHub"] = "Server=localhost;Database=ServiceHub;Integrated Security=True",
        ["Admin:Email"] = "admin@example.invalid",
        ["Admin:Password"] = Guid.NewGuid().ToString(),
        ["Admin:FullName"] = "Test Admin",
        ["Admin:PhoneNumber"] = "1234567890"
    };

    private static ServiceProvider CreateProvider(Dictionary<string, string?> settings, ReadOnlyUserStore store)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        services.RemoveAll<IUserStore<ApplicationUser>>();
        services.AddSingleton<IUserStore<ApplicationUser>>(store);
        return services.BuildServiceProvider();
    }

    private sealed class ReadOnlyUserStore(bool isAdmin) :
        IUserEmailStore<ApplicationUser>, IUserRoleStore<ApplicationUser>
    {
        private readonly ApplicationUser user = new()
        {
            UserName = "admin@example.invalid",
            Email = "admin@example.invalid",
            FullName = "Test Admin",
            NormalizedPhoneNumber = "1234567890"
        };

        public int Lookups { get; private set; }
        public int Writes { get; private set; }

        public Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        {
            Lookups++;
            return Task.FromResult<ApplicationUser?>(user);
        }

        public Task<bool> IsInRoleAsync(ApplicationUser value, string roleName, CancellationToken cancellationToken) =>
            Task.FromResult(isAdmin);

        public Task AddToRoleAsync(ApplicationUser value, string roleName, CancellationToken cancellationToken) =>
            RejectWrite();
        public Task RemoveFromRoleAsync(ApplicationUser value, string roleName, CancellationToken cancellationToken) =>
            RejectWrite();
        public Task<IdentityResult> CreateAsync(ApplicationUser value, CancellationToken cancellationToken) => RejectIdentityWrite();
        public Task<IdentityResult> UpdateAsync(ApplicationUser value, CancellationToken cancellationToken) => RejectIdentityWrite();
        public Task<IdentityResult> DeleteAsync(ApplicationUser value, CancellationToken cancellationToken) => RejectIdentityWrite();

        private Task RejectWrite()
        {
            Writes++;
            throw new InvalidOperationException("Unexpected Identity write.");
        }
        private Task<IdentityResult> RejectIdentityWrite()
        {
            Writes++;
            throw new InvalidOperationException("Unexpected Identity write.");
        }

        public Task<string> GetUserIdAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GetUserNameAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetUserNameAsync(ApplicationUser value, string? userName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetNormalizedUserNameAsync(ApplicationUser value, string? name, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetEmailAsync(ApplicationUser value, string? email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GetEmailAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> GetEmailConfirmedAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetEmailConfirmedAsync(ApplicationUser value, bool confirmed, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GetNormalizedEmailAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetNormalizedEmailAsync(ApplicationUser value, string? email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IList<string>> GetRolesAsync(ApplicationUser value, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IList<ApplicationUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Dispose() { }
    }
}
