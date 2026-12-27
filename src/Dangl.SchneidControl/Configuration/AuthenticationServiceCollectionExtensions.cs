using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace Dangl.SchneidControl.Configuration
{
    public static class AuthenticationServiceCollectionExtensions
    {
        public static IServiceCollection AddSchneidControlAuthentication(
            this IServiceCollection services,
            AuthenticationSettings settings)
        {
            services.AddSingleton(settings);

            services.AddAuthorization(options =>
            {
                if (!settings.Enabled)
                {
                    options.FallbackPolicy = null;
                    options.AddPolicy(AuthenticationConstants.ReadPolicy, policy =>
                        policy.RequireAssertion(_ => true));
                    options.AddPolicy(AuthenticationConstants.WritePolicy, policy =>
                        policy.RequireAssertion(_ => true));
                    return;
                }

                options.AddPolicy(AuthenticationConstants.ReadPolicy, policy =>
                    policy.RequireAssertion(context => settings.HasReadAccess(context.User)));
                options.AddPolicy(AuthenticationConstants.WritePolicy, policy =>
                    policy.RequireAssertion(context => settings.HasWriteAccess(context.User)));
            });

            if (!settings.Enabled)
            {
                return services;
            }

            var authentication = services.AddAuthentication(options =>
            {
                options.DefaultScheme = AuthenticationConstants.PolicyScheme;
                options.DefaultChallengeScheme = AuthenticationConstants.PolicyScheme;
                options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddPolicyScheme(AuthenticationConstants.PolicyScheme, null, options =>
            {
                options.ForwardDefaultSelector = context =>
                {
                    var authorization = context.Request.Headers.Authorization.ToString();
                    return settings.JwtEnabled
                        && authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                            ? JwtBearerDefaults.AuthenticationScheme
                            : CookieAuthenticationDefaults.AuthenticationScheme;
                };
            })
            .AddCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.LoginPath = "/identity/login";
                options.Events.OnRedirectToLogin = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    }

                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api"))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }

                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
            })
            .AddOpenIdConnect(options =>
            {
                options.Authority = settings.Authority;
                options.ClientId = settings.ClientId;
                options.ClientSecret = settings.ClientSecret;
                options.CallbackPath = "/signin-oidc";
                options.SignedOutCallbackPath = "/signout-callback-oidc";
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.SaveTokens = true;
                options.TokenValidationParameters.NameClaimType = "name";
                options.Scope.Clear();
                foreach (var scope in settings.Scopes)
                {
                    options.Scope.Add(scope);
                }
                options.ClaimActions.MapUniqueJsonKey(settings.AccessClaimType, settings.AccessClaimType);
                if (!string.IsNullOrWhiteSpace(settings.ApiAudience))
                {
                    options.Events.OnTokenValidated = async context =>
                    {
                        var accessToken = context.TokenEndpointResponse?.AccessToken;
                        if (string.IsNullOrWhiteSpace(accessToken))
                        {
                            context.Fail("The token endpoint response did not contain an access token");
                            return;
                        }

                        var configuration = await options.ConfigurationManager!
                            .GetConfigurationAsync(context.HttpContext.RequestAborted);
                        var validationParameters = options.TokenValidationParameters.Clone();
                        validationParameters.ValidAudience = settings.ApiAudience;
                        validationParameters.ValidAudiences = null;
                        validationParameters.ValidIssuer = configuration.Issuer;
                        validationParameters.ValidIssuers = null;
                        validationParameters.IssuerSigningKeys = configuration.SigningKeys;
                        validationParameters.ValidateLifetime = true;

                        var tokenValidationResult = await new JsonWebTokenHandler()
                            .ValidateTokenAsync(accessToken, validationParameters);
                        if (!tokenValidationResult.IsValid)
                        {
                            context.Fail(
                                new SecurityTokenValidationException(
                                    "The OIDC access token failed validation",
                                    tokenValidationResult.Exception));
                            return;
                        }

                        var accessClaims = tokenValidationResult.ClaimsIdentity!
                            .FindAll(settings.AccessClaimType)
                            .Select(claim => new Claim(claim.Type, claim.Value));
                        (context.Principal!.Identity as ClaimsIdentity)?.AddClaims(accessClaims);
                    };
                }
            });

            if (settings.JwtEnabled)
            {
                authentication.AddJwtBearer(options =>
                {
                    options.Authority = settings.Authority;
                    options.Audience = settings.JwtAudience;
                    options.MapInboundClaims = false;
                });
            }

            return services;
        }
    }
}
