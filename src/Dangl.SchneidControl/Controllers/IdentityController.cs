using Dangl.SchneidControl.Configuration;
using Dangl.SchneidControl.Models.Controllers.Identity;
using Dangl.SchneidControl.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dangl.SchneidControl.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("/identity")]
    public class IdentityController : ControllerBase
    {
        private readonly AuthenticationSettings _settings;
        private readonly StatsEnabledService _statsEnabledService;

        public IdentityController(
            AuthenticationSettings settings,
            StatsEnabledService statsEnabledService)
        {
            _settings = settings;
            _statsEnabledService = statsEnabledService;
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (!_settings.Enabled)
            {
                return NotFound();
            }

            returnUrl ??= "/";
            if (!Url.IsLocalUrl(returnUrl))
            {
                return BadRequest();
            }

            return Challenge(
                new AuthenticationProperties { RedirectUri = returnUrl },
                OpenIdConnectDefaults.AuthenticationScheme);
        }

        [HttpGet("session")]
        public IActionResult GetSession([FromServices] IAntiforgery antiforgery)
        {
            var tokens = antiforgery.GetAndStoreTokens(HttpContext);
            var canRead = !_settings.Enabled || _settings.HasReadAccess(User);
            var canWrite = !_settings.Enabled || _settings.HasWriteAccess(User);

            return Ok(new IdentitySession
            {
                AuthenticationEnabled = _settings.Enabled,
                IsAuthenticated = !_settings.Enabled || User.Identity?.IsAuthenticated == true,
                CanRead = canRead,
                CanWrite = canWrite,
                StatsEnabled = canRead && _statsEnabledService.CheckIfStatsAreEnabled(),
                UserName = User.Identity?.Name,
                BuildVersion = canRead ? VersionsService.Version : null,
                BuildDateUtc = canRead ? VersionsService.BuildDateUtc : null,
                AntiforgeryToken = tokens.RequestToken!
            });
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            if (!_settings.Enabled || User.Identity?.IsAuthenticated != true)
            {
                return LocalRedirect("/");
            }

            var properties = new AuthenticationProperties
            {
                RedirectUri = "/identity/login"
            };
            return SignOut(
                properties,
                CookieAuthenticationDefaults.AuthenticationScheme,
                OpenIdConnectDefaults.AuthenticationScheme);
        }
    }
}
