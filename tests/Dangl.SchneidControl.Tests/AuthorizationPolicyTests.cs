using Dangl.SchneidControl.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace Dangl.SchneidControl.Tests;

public class AuthorizationPolicyTests
{
    [Fact]
    public async Task ReadAccessIsAllowedForReadClaim()
    {
        var authorization = GetAuthorizationService();

        var result = await authorization.AuthorizeAsync(
            CreatePrincipal("schneid_control_access", "read"),
            resource: null,
            policyName: AuthenticationConstants.ReadPolicy);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task ReadAccessIsAllowedForWriteClaim()
    {
        var authorization = GetAuthorizationService();

        var result = await authorization.AuthorizeAsync(
            CreatePrincipal("schneid_control_access", "read-write"),
            resource: null,
            policyName: AuthenticationConstants.ReadPolicy);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task JwtClientClaimIsAllowedForWrite()
    {
        var authorization = GetAuthorizationService();

        var result = await authorization.AuthorizeAsync(
            CreatePrincipal("client_schneid_control_access", "read-write"),
            resource: null,
            policyName: AuthenticationConstants.WritePolicy);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task ReadClaimIsRejectedForWrite()
    {
        var authorization = GetAuthorizationService();

        var result = await authorization.AuthorizeAsync(
            CreatePrincipal("schneid_control_access", "read"),
            resource: null,
            policyName: AuthenticationConstants.WritePolicy);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AuthenticatedUserWithoutAccessClaimIsRejected()
    {
        var authorization = GetAuthorizationService();

        var result = await authorization.AuthorizeAsync(
            CreatePrincipal("other_claim", "other_value"),
            resource: null,
            policyName: AuthenticationConstants.ReadPolicy);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task ExplicitlyDisabledAuthenticationAllowsPolicies()
    {
        var authorization = GetAuthorizationService(enabled: false);
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        var readResult = await authorization.AuthorizeAsync(
            anonymous,
            resource: null,
            policyName: AuthenticationConstants.ReadPolicy);
        var writeResult = await authorization.AuthorizeAsync(
            anonymous,
            resource: null,
            policyName: AuthenticationConstants.WritePolicy);

        Assert.True(readResult.Succeeded);
        Assert.True(writeResult.Succeeded);
    }

    private static IAuthorizationService GetAuthorizationService(bool enabled = true)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSchneidControlAuthentication(new AuthenticationSettings
        {
            Enabled = enabled,
            Authority = "https://identity.example.test",
            ClientId = "client",
            ClientSecret = "secret"
        });

        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    private static ClaimsPrincipal CreatePrincipal(string claimType, string claimValue)
    {
        return new ClaimsPrincipal(
            new ClaimsIdentity(
                [new Claim(claimType, claimValue)],
                authenticationType: "Test"));
    }
}
