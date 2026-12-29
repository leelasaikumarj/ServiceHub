using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Domain.Catalogue;
using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Infrastructure.Identity;
using ServiceHub.Infrastructure.Persistence;
using DomainServiceRequest = ServiceHub.Domain.ServiceRequests.ServiceRequest;

namespace ServiceHub.IntegrationTests;

public sealed class ServiceRequestSqlServerTests : IClassFixture<ServiceRequestSqlServerTests.TestApplication>, IDisposable
{
    private readonly TestApplication application;
    private readonly HttpClient client;

    public ServiceRequestSqlServerTests(TestApplication application)
    {
        this.application = application;
        client = application.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task CustomerCanCreateListAndReadOnlyOwnedRequests()
    {
        var owner = await application.CreateCustomerAsync();
        var other = await application.CreateCustomerAsync();
        try
        {
            var first = await CreateRequestAsync(owner, owner.ServiceId);
            var second = await CreateRequestAsync(owner, owner.ServiceId);
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);

            var firstRequest = await first.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            var secondRequest = await second.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(firstRequest);
            Assert.NotNull(secondRequest);
            Assert.NotEqual(firstRequest.Id, secondRequest.Id);
            Assert.Equal(firstRequest.CreatedAt.AddDays(7), firstRequest.ExpiresAt);
            Assert.Equal("Synthetic city", firstRequest.City);
            Assert.Equal("Synthetic state", firstRequest.State);
            Assert.Equal("500081", firstRequest.PostalCode);
            Assert.Equal("Synthetic landmark", firstRequest.Landmark);
            var stored = await application.ReadRequestAsync(firstRequest.Id);
            Assert.NotNull(stored);
            Assert.Equal(firstRequest.AddressLine, stored.AddressLine);
            Assert.Equal(firstRequest.City, stored.City);
            Assert.Equal(firstRequest.State, stored.State);
            Assert.Equal(firstRequest.PostalCode, stored.PostalCode);
            Assert.Equal(firstRequest.Landmark, stored.Landmark);
            Assert.Equal(firstRequest.Latitude, stored.Latitude);
            Assert.Equal(firstRequest.Longitude, stored.Longitude);

            using var ownerRequest = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/service-requests", owner);
            var ownerResponse = await client.SendAsync(ownerRequest);
            Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
            var page = await ownerResponse.Content.ReadFromJsonAsync<Page<ServiceRequestInfo>>();
            Assert.Equal(2, page!.TotalRecords);
            Assert.All(page.Items, item => Assert.Equal("Open", item.Status));
            Assert.All(page.Items, item => Assert.Equal("Synthetic city", item.City));

            using var otherRequest = AuthorizedRequest(
                HttpMethod.Get, $"/api/v1/customer/service-requests/{firstRequest.Id}", other);
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(otherRequest)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
            await application.DeleteCustomerAsync(other);
        }
    }

    [Fact]
    public async Task CustomerCanCancelAnOpenRequestAndCannotCancelItTwice()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            var create = await CreateRequestAsync(owner, owner.ServiceId);
            var created = await create.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(created);

            using var cancel = AuthorizedRequest(
                HttpMethod.Patch, $"/api/v1/customer/service-requests/{created.Id}/cancel", owner);
            var response = await client.SendAsync(cancel);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var cancelled = await response.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.Equal("Cancelled", cancelled!.Status);
            Assert.NotNull(cancelled.CancelledAt);

            using var repeat = AuthorizedRequest(
                HttpMethod.Patch, $"/api/v1/customer/service-requests/{created.Id}/cancel", owner);
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(repeat)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task LegacyRequestWithoutAdditionalAddressFieldsRemainsReadable()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            var requestId = await application.InsertLegacyRequestAsync(owner);
            using var request = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/service-requests/{requestId}", owner);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(result);
            Assert.Equal("Synthetic legacy address", result.AddressLine);
            Assert.Null(result.City);
            Assert.Null(result.State);
            Assert.Null(result.PostalCode);
            Assert.Null(result.Landmark);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task RequestCreationRejectsInactiveServicesAndInvalidCoordinates()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            await application.SetServiceActiveAsync(owner.ServiceId, false);
            var inactive = await CreateRequestAsync(owner, owner.ServiceId);
            Assert.Equal(HttpStatusCode.BadRequest, inactive.StatusCode);

            await application.SetServiceActiveAsync(owner.ServiceId, true);
            using var invalid = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalid.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, latitude: 91m));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalid)).StatusCode);

            using var invalidLongitude = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalidLongitude.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, longitude: -181m));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidLongitude)).StatusCode);

            using var invalidPin = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalidPin.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, postalCode: "12345"));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidPin)).StatusCode);

            using var optionalPin = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            optionalPin.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, postalCode: null));
            Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(optionalPin)).StatusCode);

            using var missingCity = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            missingCity.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, city: " "));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(missingCity)).StatusCode);

            var missingService = await CreateRequestAsync(owner, Guid.NewGuid());
            Assert.Equal(HttpStatusCode.BadRequest, missingService.StatusCode);

            using var invalidType = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalidType.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, requestType: "Other"));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidType)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task CustomerEndpointRequiresCustomerRoleAndAuthentication()
    {
        using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/api/v1/customer/service-requests");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(anonymous)).StatusCode);

        var professional = await application.CreateCustomerAsync(AccountRoles.Professional);
        try
        {
            using var request = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/service-requests", professional);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(request)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(professional);
        }
    }

    [Fact]
    public async Task ExpiryProcessorClosesDueOpenRequestsOnlyOnce()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), owner.ProfileId, owner.ServiceId, "A synthetic expired request",
                ServiceRequestType.KnownProblem, false, "Test address", "Test city", null, null, null, 17.4m, 78.4m,
                DateTimeOffset.UtcNow.AddDays(-8));
            Assert.False(request.TryCancel(DateTimeOffset.UtcNow));
            await application.InsertRequestAsync(request);

            var cancelled = DomainServiceRequest.Create(
                Guid.NewGuid(), owner.ProfileId, owner.ServiceId, "A synthetic cancelled request",
                ServiceRequestType.KnownProblem, false, "Test address", "Test city", null, null, null, 17.4m, 78.4m,
                DateTimeOffset.UtcNow.AddDays(-8));
            Assert.True(cancelled.TryCancel(cancelled.CreatedAt));
            await application.InsertRequestAsync(cancelled);

            var processor = application.Services.GetRequiredService<IServiceRequestExpiryProcessor>();
            Assert.Equal(1, await processor.CloseExpiredAsync(DateTimeOffset.UtcNow, CancellationToken.None));
            Assert.Equal(0, await processor.CloseExpiredAsync(DateTimeOffset.UtcNow, CancellationToken.None));
            var stored = await application.ReadRequestAsync(request.Id);
            Assert.Equal(ServiceRequestStatus.Closed, stored!.Status);
            Assert.NotNull(stored.ClosedAt);
            Assert.Equal(ServiceRequestStatus.Cancelled, (await application.ReadRequestAsync(cancelled.Id))!.Status);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    private async Task<HttpResponseMessage> CreateRequestAsync(TestApplication.TestCustomer customer, Guid serviceId)
    {
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", customer);
        request.Content = JsonContent.Create(application.ValidRequest(serviceId));
        return await client.SendAsync(request);
    }

    private static HttpRequestMessage AuthorizedRequest(
        HttpMethod method,
        string path,
        TestApplication.TestCustomer customer)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customer.AccessToken);
        return request;
    }

    public void Dispose() => client.Dispose();

    public sealed class TestApplication : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly string connectionString =
            Environment.GetEnvironmentVariable("SERVICEHUB_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Set SERVICEHUB_TEST_CONNECTION to an isolated SQL Server test database.");

        private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

        public async Task InitializeAsync()
        {
            await using var db = new ServiceHubDbContext(
                new DbContextOptionsBuilder<ServiceHubDbContext>().UseSqlServer(connectionString).Options);
            await db.Database.MigrateAsync();
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await base.DisposeAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Jwt:SigningKey", signingKey);
            builder.UseSetting("Jwt:Issuer", "service-request-test-issuer");
            builder.UseSetting("Jwt:Audience", "service-request-test-audience");
            builder.UseSetting("Jwt:ExpiryMinutes", "15");
            builder.UseSetting("ConnectionStrings:ServiceHub", connectionString);
        }

        public CreateServiceRequestRequest ValidRequest(
            Guid serviceId,
            decimal latitude = 17.4m,
            decimal longitude = 78.4m,
            string city = "Synthetic city",
            string? postalCode = "500081",
            string requestType = "KnownProblem") => new()
        {
            ServiceId = serviceId,
            Description = "A synthetic customer request for a repair.",
            RequestType = requestType,
            RequiresInspection = false,
            AddressLine = "Synthetic test address",
            City = city,
            State = "Synthetic state",
            PostalCode = postalCode,
            Landmark = "Synthetic landmark",
            Latitude = latitude,
            Longitude = longitude
        };

        public async Task<TestCustomer> CreateCustomerAsync(string role = AccountRoles.Customer)
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTimeOffset.UtcNow;
            var user = new ApplicationUser
            {
                Id = id,
                UserName = $"{id}@example.invalid",
                NormalizedUserName = $"{id}@EXAMPLE.INVALID",
                Email = $"{id}@example.invalid",
                NormalizedEmail = $"{id}@EXAMPLE.INVALID",
                PhoneNumber = "1234567890",
                NormalizedPhoneNumber = id,
                FullName = "Synthetic Test User",
                EmailConfirmed = true
            };
            var profile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                CreatedAt = now,
                UpdatedAt = now
            };
            var category = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                Name = $"Synthetic {id}",
                Description = null,
                ImageUrl = null,
                IsActive = true,
                DisplayOrder = 0,
                CreatedAt = now,
                UpdatedAt = now
            };
            var service = new Service
            {
                Id = Guid.NewGuid(),
                CategoryId = category.Id,
                Name = "Synthetic test service",
                Description = null,
                ImageUrl = null,
                IsActive = true,
                DisplayOrder = 0,
                CreatedAt = now,
                UpdatedAt = now
            };

            await using var db = CreateDbContext();
            db.Users.Add(user);
            db.CustomerProfiles.Add(profile);
            db.ServiceCategories.Add(category);
            db.Services.Add(service);
            await db.SaveChangesAsync();

            var account = new AccountInfo(user.Id, user.FullName, user.Email!, user.PhoneNumber!, [role], null, null);
            var token = Services.GetRequiredService<TokenService>().Create(account).AccessToken;
            return new TestCustomer(user.Id, profile.Id, category.Id, service.Id, token);
        }

        public async Task SetServiceActiveAsync(Guid serviceId, bool active)
        {
            await using var db = CreateDbContext();
            await db.Services.Where(service => service.Id == serviceId)
                .ExecuteUpdateAsync(updates => updates.SetProperty(service => service.IsActive, active));
        }

        public async Task InsertRequestAsync(DomainServiceRequest request)
        {
            await using var db = CreateDbContext();
            db.ServiceRequests.Add(request);
            await db.SaveChangesAsync();
        }

        public async Task<Guid> InsertLegacyRequestAsync(TestCustomer owner)
        {
            var id = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddDays(7);
            await using var db = CreateDbContext();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO dbo.ServiceRequests
                    (Id, CustomerProfileId, ServiceId, Description, RequestType, RequiresInspection,
                     AddressLine, Latitude, Longitude, Status, CreatedAt, UpdatedAt, ExpiresAt)
                VALUES ({id}, {owner.ProfileId}, {owner.ServiceId}, {"Synthetic legacy request"},
                        {"KnownProblem"}, {false}, {"Synthetic legacy address"}, {17.4m}, {78.4m},
                        {"Open"}, {now}, {now}, {expiresAt})
                """);
            return id;
        }

        public async Task<DomainServiceRequest?> ReadRequestAsync(Guid id)
        {
            await using var db = CreateDbContext();
            return await db.ServiceRequests.AsNoTracking().SingleOrDefaultAsync(request => request.Id == id);
        }

        public async Task DeleteCustomerAsync(TestCustomer customer)
        {
            await using var db = CreateDbContext();
            await db.ServiceRequests.Where(request => request.CustomerProfileId == customer.ProfileId).ExecuteDeleteAsync();
            await db.ProfessionalServices.Where(association => association.ServiceId == customer.ServiceId).ExecuteDeleteAsync();
            await db.Services.Where(service => service.Id == customer.ServiceId).ExecuteDeleteAsync();
            await db.ServiceCategories.Where(category => category.Id == customer.CategoryId).ExecuteDeleteAsync();
            await db.CustomerProfiles.Where(profile => profile.Id == customer.ProfileId).ExecuteDeleteAsync();
            await db.Users.Where(user => user.Id == customer.UserId).ExecuteDeleteAsync();
        }

        private ServiceHubDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<ServiceHubDbContext>().UseSqlServer(connectionString).Options);

        public sealed record TestCustomer(
            string UserId,
            Guid ProfileId,
            Guid CategoryId,
            Guid ServiceId,
            string AccessToken);
    }
}
