using Dangl.SchneidControl.Configuration;
using Dangl.SchneidControl.Controllers;
using Dangl.SchneidControl.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Security.Claims;
using System.Text.Json;

namespace Dangl.SchneidControl.Tests;

public class AuthenticationEndpointTests
{
    [Fact]
    public async Task AuthenticatedLocalLogoutSignsOutOnlyCookie()
    {
        var controller = new IdentityController(
            new AuthenticationSettings(),
            new StatsEnabledService(false))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(
                            [],
                            authenticationType: CookieAuthenticationDefaults.AuthenticationScheme))
                }
            }
        };

        var authenticationService = new RecordingAuthenticationService();
        controller.HttpContext.RequestServices = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(authenticationService)
            .BuildServiceProvider();

        var result = await controller.LogoutAsync();

        var redirect = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("/", redirect.Url);
        Assert.Equal(
            CookieAuthenticationDefaults.AuthenticationScheme,
            authenticationService.SignedOutScheme);
    }

    [Theory]
    [InlineData("/api/values/outer-temperature", "GET")]
    [InlineData("/api/values/station-diagnostics", "GET")]
    [InlineData("/api/config/target-boiler-temperature?targetTemperature=68", "POST")]
    [InlineData("/api/heat-meter-replacements", "GET")]
    [InlineData("/api/heat-meter-replacements?heatMeterReplacementId=1", "DELETE")]
    public async Task ApiEndpointsRejectAnonymousRequests(string path, string method)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StatusEndpointIsAnonymousAndMinimal()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/status");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(document.RootElement.GetProperty("isHealthy").GetBoolean());
        Assert.False(document.RootElement.TryGetProperty("environment", out _));
        Assert.False(document.RootElement.TryGetProperty("statsEnabled", out _));
    }

    [Fact]
    public async Task ProductionDoesNotExposeSwagger()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/swagger/swagger.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ExplicitlyDisabledAuthenticationAllowsControllerRequests()
    {
        await using var factory = CreateFactory(authenticationEnabled: false);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.PostAsync(
            "/api/config/transfer-station-mode?transferStationMode=999",
            content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousSessionExposesPermissionsAndAntiforgeryToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/identity/session");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(document.RootElement.GetProperty("authenticationEnabled").GetBoolean());
        Assert.False(document.RootElement.GetProperty("isAuthenticated").GetBoolean());
        Assert.False(document.RootElement.GetProperty("canRead").GetBoolean());
        Assert.False(document.RootElement.GetProperty("canWrite").GetBoolean());
        Assert.Equal(
            System.Text.Json.JsonValueKind.Null,
            document.RootElement.GetProperty("buildVersion").ValueKind);
        Assert.Equal(
            System.Text.Json.JsonValueKind.Null,
            document.RootElement.GetProperty("buildDateUtc").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("antiforgeryToken").GetString()));
    }

    [Fact]
    public async Task CookieAuthenticatedUnsafeRequestRequiresAntiforgeryToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var sessionResponse = await client.GetAsync("/identity/session");
        using var sessionDocument = JsonDocument.Parse(
            await sessionResponse.Content.ReadAsStringAsync());
        var token = sessionDocument.RootElement
            .GetProperty("antiforgeryToken")
            .GetString();

        using var invalidResponse = await client.PostAsync("/identity/logout", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/identity/logout");
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var validResponse = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Redirect, validResponse.StatusCode);
        Assert.Equal("/", validResponse.Headers.Location?.OriginalString);
    }

    private static WebApplicationFactory<Program> CreateFactory(bool authenticationEnabled = true)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("SchneidModbusIpAddress", "127.0.0.1");
                builder.UseSetting("SchneidModbusTcpPort", "1502");
                builder.UseSetting("Authentication:Enabled", authenticationEnabled.ToString());
                builder.UseSetting("Authentication:Authority", "https://identity.example.test");
                builder.UseSetting("Authentication:ClientId", "client");
                builder.UseSetting("Authentication:ClientSecret", "secret");
            });
    }

    private sealed class RecordingAuthenticationService : IAuthenticationService
    {
        public string? SignedOutScheme { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(
            HttpContext context,
            string? scheme)
        {
            throw new NotSupportedException();
        }

        public Task ChallengeAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            throw new NotSupportedException();
        }

        public Task ForbidAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            throw new NotSupportedException();
        }

        public Task SignInAsync(
            HttpContext context,
            string? scheme,
            ClaimsPrincipal principal,
            AuthenticationProperties? properties)
        {
            throw new NotSupportedException();
        }

        public Task SignOutAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            SignedOutScheme = scheme;
            return Task.CompletedTask;
        }
    }
}
