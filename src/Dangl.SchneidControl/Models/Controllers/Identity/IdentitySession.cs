namespace Dangl.SchneidControl.Models.Controllers.Identity
{
    public class IdentitySession
    {
        public bool AuthenticationEnabled { get; set; }

        public bool IsAuthenticated { get; set; }

        public bool CanRead { get; set; }

        public bool CanWrite { get; set; }

        public bool StatsEnabled { get; set; }

        public string? UserName { get; set; }

        public string? BuildVersion { get; set; }

        public DateTime? BuildDateUtc { get; set; }

        public string AntiforgeryToken { get; set; }
    }
}
