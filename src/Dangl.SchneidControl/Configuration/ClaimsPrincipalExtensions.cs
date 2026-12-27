using System.Security.Claims;

namespace Dangl.SchneidControl.Configuration
{
    public static class ClaimsPrincipalExtensions
    {
        public static string GetAuditIdentifier(this ClaimsPrincipal? principal)
        {
            return principal?.Identity?.Name
                ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal?.FindFirstValue("sub")
                ?? "anonymous";
        }
    }
}
