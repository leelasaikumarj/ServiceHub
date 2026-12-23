using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;

namespace ServiceHub.IntegrationTests;

public sealed class SwaggerTests : IClassFixture<AuthEndpointTests.TestApplication>
{
    private readonly AuthEndpointTests.TestApplication application;
    private readonly HttpClient client;

    public SwaggerTests(AuthEndpointTests.TestApplication application)
    {
        this.application = application;
        client = application.CreateClient();
    }

    [Fact]
    public async Task DevelopmentSwaggerAndDocumentAreAnonymousAndDescribeBearerAuthorization()
    {
        var ui = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", scheme.GetProperty("bearerFormat").GetString());

        var paths = root.GetProperty("paths");
        var protectedOperation = paths.GetProperty("/api/v1/auth/me").GetProperty("get");
        Assert.True(protectedOperation.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        var publicOperation = paths.GetProperty("/api/v1/auth/login").GetProperty("post");
        Assert.False(publicOperation.TryGetProperty("security", out _));
        var publicCatalogue = paths.GetProperty("/api/v1/service-categories").GetProperty("get");
        Assert.False(publicCatalogue.TryGetProperty("security", out _));
    }

    [Fact]
    public async Task SwaggerBearerAuthenticationDoesNotBypassProtectedEndpoints()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        var account = new AccountInfo("customer@example.invalid", "Test User", "customer@example.invalid",
            "1234567890", [AccountRoles.Customer], null, null);
        var token = application.Services.GetRequiredService<TokenService>().Create(account);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task ProductionDoesNotServeSwaggerOrOpenApiEvenToAuthenticatedUsers()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-client");
            builder.UseSetting("Jwt:ExpiryMinutes", "15");
            builder.UseSetting("ConnectionStrings:ServiceHub", "Server=localhost;Database=ServiceHub;Integrated Security=True");
        });
        using var production = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        var account = new AccountInfo("test-user", "Test User", "test@example.invalid", "1234567890", [], null, null);
        var token = factory.Services.GetRequiredService<TokenService>().Create(account);
        production.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, (await production.GetAsync("/swagger/index.html")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await production.GetAsync("/openapi/v1.json")).StatusCode);
    }
}
