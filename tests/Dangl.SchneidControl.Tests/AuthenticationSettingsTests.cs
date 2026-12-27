using Dangl.SchneidControl.Configuration;
using static Dangl.SchneidControl.Configuration.SchneidControlSettings;

namespace Dangl.SchneidControl.Tests;

public class AuthenticationSettingsTests
{
    [Fact]
    public void EnabledAuthenticationRequiresCompleteOidcConfiguration()
    {
        var settings = new AuthenticationSettings();

        var exception = Assert.Throws<AppConfigException>(settings.Validate);

        Assert.Contains(nameof(AuthenticationSettings.Authority), exception.Message);
    }

    [Fact]
    public void ExplicitlyDisabledAuthenticationDoesNotRequireOidcConfiguration()
    {
        var settings = new AuthenticationSettings
        {
            Enabled = false
        };

        settings.Validate();
    }

    [Fact]
    public void JwtAuthenticationRequiresAudience()
    {
        var settings = new AuthenticationSettings
        {
            Authority = "https://identity.example.test",
            ClientId = "client",
            ClientSecret = "secret",
            JwtEnabled = true
        };

        var exception = Assert.Throws<AppConfigException>(settings.Validate);

        Assert.Contains(nameof(AuthenticationSettings.JwtAudience), exception.Message);
    }

    [Fact]
    public void OpenIdScopeMustAlwaysBeRequested()
    {
        var settings = new AuthenticationSettings
        {
            Authority = "https://identity.example.test",
            ClientId = "client",
            ClientSecret = "secret",
            Scopes = ["profile"]
        };

        var exception = Assert.Throws<AppConfigException>(settings.Validate);

        Assert.Contains("openid", exception.Message);
    }
}
