using Dangl.SchneidControl.Models.Controllers.Status;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Dangl.SchneidControl.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("/api/status")]
    public class StatusController : ControllerBase
    {
        [HttpGet("")]
        [ProducesResponseType(typeof(Status), (int)HttpStatusCode.OK)]
        public IActionResult GetStatus()
        {
            return Ok(new Status
            {
                IsHealthy = true
            });
        }
    }
}
