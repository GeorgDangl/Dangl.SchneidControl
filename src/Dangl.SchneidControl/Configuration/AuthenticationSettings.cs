using System.Security.Claims;
using static Dangl.SchneidControl.Configuration.SchneidControlSettings;

namespace Dangl.SchneidControl.Configuration
{
    public class AuthenticationSettings
    {
        public bool Enabled { get; set; } = true;

        public string Authority { get; set; }

        public string ClientId { get; set; }

        public string ClientSecret { get; set; }

        public bool JwtEnabled { get; set; }

        public string JwtAudience { get; set; }

        public string ApiAudience { get; set; }

        public string AccessClaimType { get; set; } = "schneid_control_access";

        public string ReadClaimValue { get; set; } = "read";

        public string WriteClaimValue { get; set; } = "read-write";

        public List<string> Scopes { get; set; } = ["openid", "profile"];

        public bool HasReadAccess(ClaimsPrincipal user)
        {
            return user.Identity?.IsAuthenticated == true
                && user.Claims.Any(claim =>
                    claim.Type == AccessClaimType
                    && (claim.Value == ReadClaimValue || claim.Value == WriteClaimValue));
        }

        public bool HasWriteAccess(ClaimsPrincipal user)
        {
            return user.Identity?.IsAuthenticated == true
                && user.HasClaim(AccessClaimType, WriteClaimValue);
        }

        public void Validate()
        {
            if (!Enabled)
            {
                return;
            }

            if (!Uri.TryCreate(Authority, UriKind.Absolute, out var authority)
                || authority.Scheme != Uri.UriSchemeHttps)
            {
                throw new AppConfigException($"{nameof(Authority)} must be an absolute HTTPS URI when authentication is enabled");
            }

            if (string.IsNullOrWhiteSpace(ClientId))
            {
                throw new AppConfigException($"{nameof(ClientId)} is required when authentication is enabled");
            }

            if (string.IsNullOrWhiteSpace(ClientSecret))
            {
                throw new AppConfigException($"{nameof(ClientSecret)} is required when authentication is enabled");
            }

            if (string.IsNullOrWhiteSpace(AccessClaimType)
                || string.IsNullOrWhiteSpace(ReadClaimValue)
                || string.IsNullOrWhiteSpace(WriteClaimValue)
                || !Scopes.Contains("openid", StringComparer.Ordinal)
                || Scopes.Any(string.IsNullOrWhiteSpace))
            {
                throw new AppConfigException("Access claim settings and an OIDC scope list containing openid are required when authentication is enabled");
            }

            if (JwtEnabled && string.IsNullOrWhiteSpace(JwtAudience))
            {
                throw new AppConfigException($"{nameof(JwtAudience)} is required when JWT authentication is enabled");
            }

            if (ApiAudience != null && string.IsNullOrWhiteSpace(ApiAudience))
            {
                throw new AppConfigException($"{nameof(ApiAudience)} cannot be empty when configured");
            }
        }
    }
}
