using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Infrastructure.Identity;

namespace ServiceHub.IntegrationTests;

public sealed class CatalogueAuthorizationTests : IClassFixture<CatalogueAuthorizationTests.TestApplication>
{
    private readonly TestApplication application;
    private readonly HttpClient client;

    public CatalogueAuthorizationTests(TestApplication application)
    {
        this.application = application;
        client = application.CreateClient();
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData(AccountRoles.Customer, HttpStatusCode.Forbidden)]
    [InlineData(AccountRoles.Professional, HttpStatusCode.Forbidden)]
    public async Task AdminWritesRequireAdminRole(string? role, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/service-categories")
        {
            Content = JsonContent.Create(new { name = "Test category", displayOrder = 0 })
        };
        Authorize(request, role);
        Assert.Equal(expected, (await client.SendAsync(request)).StatusCode);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData(AccountRoles.Customer, HttpStatusCode.Forbidden)]
    [InlineData(AccountRoles.Admin, HttpStatusCode.Forbidden)]
    public async Task ProfessionalOperationsRequireProfessionalRole(string? role, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/professional/services");
        Authorize(request, role);
        Assert.Equal(expected, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task ProfessionalIdentityComesFromSignedOid()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/professional/services");
        Authorize(request, AccountRoles.Professional);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<Page<ProfessionalServiceInfo>>();
        Assert.Equal("test-user", Assert.Single(page!.Items).Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(AccountRoles.Customer)]
    [InlineData(AccountRoles.Professional)]
    public async Task ActiveCatalogueIsAvailableToAll(string? role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/service-categories");
        Authorize(request, role);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task InvalidPageSizeIsRejected()
    {
        var response = await client.GetAsync("/api/v1/service-categories?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdminCanCreateCategory()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/service-categories")
        {
            Content = JsonContent.Create(new { name = "Test category", displayOrder = 0 })
        };
        Authorize(request, AccountRoles.Admin);
        Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task CategoryNameOverLimitIsRejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/service-categories")
        {
            Content = JsonContent.Create(new { name = new string('x', 101), displayOrder = 0 })
        };
        Authorize(request, AccountRoles.Admin);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task ProfessionalExperienceOverLimitIsRejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/professional/services")
        {
            Content = JsonContent.Create(new { serviceId = Guid.NewGuid(), experienceYears = 101 })
        };
        Authorize(request, AccountRoles.Professional);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task ProfessionalCannotUpdateAnotherOwnersAssociation()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/professional/services/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new { experienceYears = 1, description = "test" })
        };
        Authorize(request, AccountRoles.Professional);
        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(request)).StatusCode);
    }

    private void Authorize(HttpRequestMessage request, string? role)
    {
        if (role is null) return;
        var account = new AccountInfo("test-user", "Test", "test@example.invalid", "1234567890", [role], null, null);
        var token = application.Services.GetRequiredService<TokenService>().Create(account);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
    }

    public sealed class TestApplication : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)),
                    ["Jwt:Issuer"] = "test-issuer",
                    ["Jwt:Audience"] = "test-client",
                    ["Jwt:ExpiryMinutes"] = "15"
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICatalogueService>();
                services.RemoveAll<IProfessionalServices>();
                services.RemoveAll<IDevelopmentAdminProvisioner>();
                services.AddScoped<ICatalogueService, FakeCatalogue>();
                services.AddScoped<IProfessionalServices, FakeProfessionalServices>();
                services.AddSingleton<IDevelopmentAdminProvisioner, FakeDevelopmentAdminProvisioner>();
            });
        }
    }

    private sealed class FakeCatalogue : ICatalogueService
    {
        public Task<Page<CategoryInfo>> CategoriesAsync(PageRequest page, bool includeInactive, CancellationToken ct) =>
            Task.FromResult(new Page<CategoryInfo>([], page.PageNumber, page.PageSize, 0));
        public Task<CategoryInfo?> CategoryAsync(Guid id, bool includeInactive, CancellationToken ct) => throw new NotSupportedException();
        public Task<Page<ServiceInfo>> ServicesAsync(PageRequest page, bool includeInactive, CancellationToken ct) => throw new NotSupportedException();
        public Task<ServiceInfo?> ServiceAsync(Guid id, bool includeInactive, CancellationToken ct) => throw new NotSupportedException();
        public Task<CategoryInfo> CreateCategoryAsync(CategoryRequest request, CancellationToken ct) =>
            Task.FromResult(new CategoryInfo(Guid.NewGuid(), request.Name, request.Description, request.ImageUrl,
                true, request.DisplayOrder, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
        public Task<CategoryInfo> UpdateCategoryAsync(Guid id, CategoryRequest request, CancellationToken ct) => throw new NotSupportedException();
        public Task<CategoryInfo> SetCategoryStatusAsync(Guid id, bool active, CancellationToken ct) => throw new NotSupportedException();
        public Task<ServiceInfo> CreateServiceAsync(ServiceRequest request, CancellationToken ct) => throw new NotSupportedException();
        public Task<ServiceInfo> UpdateServiceAsync(Guid id, ServiceRequest request, CancellationToken ct) => throw new NotSupportedException();
        public Task<ServiceInfo> SetServiceStatusAsync(Guid id, bool active, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeProfessionalServices : IProfessionalServices
    {
        public Task<Page<ProfessionalServiceInfo>> ListAsync(string userId, PageRequest page, CancellationToken ct) =>
            Task.FromResult(new Page<ProfessionalServiceInfo>(
                [new(Guid.Empty, Guid.Empty, Guid.Empty, "Service", "Category", 0, userId, true, true,
                    DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch)], page.PageNumber, page.PageSize, 1));
        public Task<ProfessionalServiceInfo> GetAsync(string userId, Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<ProfessionalServiceInfo> AddAsync(string userId, ProfessionalServiceRequest request, CancellationToken ct) => throw new NotSupportedException();
        public Task<ProfessionalServiceInfo> UpdateAsync(string userId, Guid id, ProfessionalServiceUpdateRequest request, CancellationToken ct) =>
            throw new CatalogueException("The requested resource was not found.", 404);
        public Task<ProfessionalServiceInfo> SetInspectionFeeAsync(string userId, Guid id, InspectionFeeRequest request, CancellationToken ct) =>
            throw new CatalogueException("The requested resource was not found.", 404);
        public Task<ProfessionalServiceInfo> SetStatusAsync(string userId, Guid id, bool active, CancellationToken ct) => throw new NotSupportedException();
    }
}
