using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Net.Http.Headers;

namespace Dangl.SchneidControl.Configuration
{
    public class AntiforgeryValidationFilter : IAsyncActionFilter
    {
        private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase)
        {
            HttpMethods.Get,
            HttpMethods.Head,
            HttpMethods.Options,
            HttpMethods.Trace
        };

        private readonly AuthenticationSettings _settings;
        private readonly IAntiforgery _antiforgery;

        public AntiforgeryValidationFilter(
            AuthenticationSettings settings,
            IAntiforgery antiforgery)
        {
            _settings = settings;
            _antiforgery = antiforgery;
        }

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var request = context.HttpContext.Request;
            if (!_settings.Enabled
                || SafeMethods.Contains(request.Method)
                || request.Headers.Authorization.ToString()
                    .StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                || !request.Headers.ContainsKey(HeaderNames.Cookie))
            {
                await next();
                return;
            }

            try
            {
                await _antiforgery.ValidateRequestAsync(context.HttpContext);
                await next();
            }
            catch (AntiforgeryValidationException)
            {
                context.Result = new BadRequestObjectResult(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Invalid antiforgery token"
                    });
            }
        }
    }
}
