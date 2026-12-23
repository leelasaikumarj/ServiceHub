using System.Net;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;
using ServiceHub.Infrastructure.Identity;

namespace ServiceHub.IntegrationTests;

public sealed class AuthEndpointTests : IClassFixture<AuthEndpointTests.TestApplication>
{
    private readonly HttpClient client;

    public AuthEndpointTests(TestApplication application)
    {
        client = application.CreateClient();
    }

    [Fact]
    public async Task CurrentUserRequiresAuthentication()
    {
        var response = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CurrentUserRejectsTamperedToken()
    {
        var session = await LoginAsync("customer@example.invalid");
        var parts = session.AccessToken.Split('.');
        parts[2] = (parts[2][0] == 'A' ? "B" : "A") + parts[2][1..];
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", string.Join('.', parts));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("customer@example.invalid", "Customer")]
    [InlineData("professional@example.invalid", "Professional")]
    public async Task LoginIssuesUsableTokenWithRole(string email, string role)
    {
        var session = await LoginAsync(email);
        Assert.Contains(role, session.User.Roles);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(session.AccessToken);
        Assert.Equal("test-issuer", token.Issuer);
        var claims = token.Claims;
        Assert.Equal(session.User.UserId, Assert.Single(claims, claim => claim.Type == "sub").Value);
        Assert.Equal(session.User.UserId, Assert.Single(claims, claim => claim.Type == "oid").Value);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == HttpStatusCode.OK,
            $"Status {response.StatusCode}; {response.Headers.WwwAuthenticate}");
        var account = await response.Content.ReadFromJsonAsync<AccountInfo>();
        Assert.Equal(email, account?.Email);
    }

    [Fact]
    public async Task WrongPasswordReturnsGenericFailure()
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = "customer@example.invalid", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Invalid email or password", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CustomerCannotAccessProfessionalRoute()
    {
        var session = await LoginAsync("customer@example.invalid");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/profiles/professional");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task BothRolesCanAccessBothProfiles()
    {
        var session = await LoginAsync("both@example.invalid");
        foreach (var route in new[] { "customer", "professional" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/profiles/{route}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var account = await response.Content.ReadFromJsonAsync<AccountInfo>();
            Assert.Equal("both@example.invalid", account?.Email);
        }
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Other")]
    public async Task PublicRegistrationRejectsUnsupportedRoles(string accountType)
    {
        var password = Guid.NewGuid().ToString();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Test User",
            email = "new@example.invalid",
            phoneNumber = "1234567890",
            password,
            confirmPassword = password,
            accountType
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsInvalidPhone()
    {
        var password = Guid.NewGuid().ToString();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Test User",
            email = "new@example.invalid",
            phoneNumber = "1------",
            password,
            confirmPassword = password,
            accountType = "Customer"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Customer")]
    [InlineData("Professional")]
    public async Task RegistrationAcceptsValidPublicAccountTypes(string accountType)
    {
        var password = Guid.NewGuid().ToString();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Test User",
            email = "new@example.invalid",
            phoneNumber = "1234567890",
            password,
            confirmPassword = password,
            accountType
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreatingProfessionalProfileKeepsCurrentUserAndReturnsBothRoles()
    {
        var session = await LoginAsync("customer@example.invalid");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/profiles/professional");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.Equal(session.User.UserId, updated?.User.UserId);
        Assert.Contains(AccountRoles.Customer, updated!.User.Roles);
        Assert.Contains(AccountRoles.Professional, updated.User.Roles);
    }

    [Fact]
    public async Task ProfileUpdateUsesTokenSubjectRatherThanSuppliedUserId()
    {
        var session = await LoginAsync("customer@example.invalid");
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/profiles/customer")
        {
            Content = JsonContent.Create(new
            {
                fullName = "Test User",
                phoneNumber = "1234567890",
                userId = "professional@example.invalid"
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var account = await response.Content.ReadFromJsonAsync<AccountInfo>();
        Assert.Equal(session.User.UserId, account?.UserId);
    }

    private async Task<TokenResponse> LoginAsync(string email)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = Guid.NewGuid().ToString() });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
    }

    public sealed class TestApplication : WebApplicationFactory<Program>
    {
        private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Jwt:SigningKey", signingKey);
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-client");
            builder.UseSetting("Jwt:ExpiryMinutes", "15");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAccountService>();
                services.AddScoped<IAccountService, FakeAccounts>();
                services.RemoveAll<IDevelopmentAdminProvisioner>();
                services.AddSingleton<IDevelopmentAdminProvisioner, FakeDevelopmentAdminProvisioner>();
            });
        }
    }

    private sealed class FakeAccounts : IAccountService
    {
        public Task<AccountResult> RegisterAsync(RegisterAccount request, CancellationToken cancellationToken) =>
            Task.FromResult(AccountResult.Success(Account(request.Email)));

        public Task<AccountInfo?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken) =>
            Task.FromResult<AccountInfo?>(password == "wrong" ? null : Account(email));

        public Task<AccountInfo?> GetAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<AccountInfo?>(Account(userId));

        public Task<AccountResult> CreateProfessionalProfileAsync(string userId, CancellationToken cancellationToken)
        {
            var account = Account(userId) with
            {
                Roles = [AccountRoles.Customer, AccountRoles.Professional],
                ProfessionalProfile = new ProfessionalProfileInfo(Guid.Empty, false, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch)
            };
            return Task.FromResult(AccountResult.Success(account));
        }

        public Task<AccountResult> UpdateProfileAsync(string userId, string profileType, UpdateAccountProfile request, CancellationToken cancellationToken) =>
            Task.FromResult(AccountResult.Success(Account(userId)));

        private static AccountInfo Account(string email)
        {
            var customer = email.StartsWith("customer", StringComparison.Ordinal) || email.StartsWith("both", StringComparison.Ordinal);
            var professional = email.StartsWith("professional", StringComparison.Ordinal) || email.StartsWith("both", StringComparison.Ordinal);
            var roles = new List<string>();
            if (customer) roles.Add(AccountRoles.Customer);
            if (professional) roles.Add(AccountRoles.Professional);
            var profile = new ProfileInfo(Guid.Empty, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
            var professionalProfile = new ProfessionalProfileInfo(Guid.Empty, false, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
            return new AccountInfo(email, "Test User", email, "1234567890", roles,
                customer ? profile : null, professional ? professionalProfile : null);
        }
    }
}
