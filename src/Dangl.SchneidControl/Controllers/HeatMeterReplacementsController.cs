using Dangl.SchneidControl.Configuration;
using Dangl.SchneidControl.Data;
using Dangl.SchneidControl.Models.Controllers.HeatMeterReplacements;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Dangl.SchneidControl.Controllers
{
    [ApiController]
    [Route("/api/heat-meter-replacements")]
    public class HeatMeterReplacementsController : ControllerBase
    {
        private readonly DataLoggingContext _context;
        private readonly ILogger<HeatMeterReplacementsController> _logger;

        public HeatMeterReplacementsController(
            DataLoggingContext context,
            ILogger<HeatMeterReplacementsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("")]
        [ProducesResponseType(typeof(List<HeatMeterReplacementViewModel>), (int)HttpStatusCode.OK)]
        public async Task<IActionResult> GetHeatMeterReplacementsAsync()
        {
            var heatMeterReplacements = await _context
                .HeatMeterReplacements
                .OrderByDescending(e => e.ReplacedAtUtc)
                .Select(e => new HeatMeterReplacementViewModel
                {
                    Id = e.Id,
                    InitialValue = e.InitialValue / 10,
                    OldMeterValue = e.OldMeterValue / 10,
                    ReplacedAtUtc = e.ReplacedAtUtc
                })
                .ToListAsync();
            return Ok(heatMeterReplacements);
        }

        [HttpDelete("")]
        [Authorize(Policy = AuthenticationConstants.WritePolicy)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        [ProducesResponseType((int)HttpStatusCode.BadRequest)]
        public async Task<IActionResult> DeleteHeatMeterReplacemenetsAsync(long heatMeterReplacementId)
        {
            var existingEntry = await _context
                .HeatMeterReplacements
                .FirstOrDefaultAsync(e => e.Id == heatMeterReplacementId);
            if (existingEntry == null)
            {
                return BadRequest();
            }

            _context.HeatMeterReplacements.Remove(existingEntry!);
            await _context.SaveChangesAsync();
            _logger.LogInformation(
                "Heat meter replacement deleted: actor={Actor}, authenticationType={AuthenticationType}, replacementId={ReplacementId}",
                User.GetAuditIdentifier(),
                User.Identity?.AuthenticationType ?? "disabled",
                existingEntry.Id);
            return NoContent();
        }

        [HttpPost("")]
        [Authorize(Policy = AuthenticationConstants.WritePolicy)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        public async Task<IActionResult> CreateHeatMeterReplacemenetAsync([FromBody] CreateHeatMeterReplacement createModel)
        {
            var heatMeterReplacement = new HeatMeterReplacement
            {
                InitialValue = createModel.InitialValue * 10,
                OldMeterValue = createModel.OldMeterValue * 10  ,
                ReplacedAtUtc = createModel.ReplacedAtUtc
            };
            _context.HeatMeterReplacements.Add(heatMeterReplacement);

            await _context.SaveChangesAsync();
            _logger.LogInformation(
                "Heat meter replacement created: actor={Actor}, authenticationType={AuthenticationType}, replacementId={ReplacementId}, initialValue={InitialValue}, oldMeterValue={OldMeterValue}, replacedAtUtc={ReplacedAtUtc}",
                User.GetAuditIdentifier(),
                User.Identity?.AuthenticationType ?? "disabled",
                heatMeterReplacement.Id,
                heatMeterReplacement.InitialValue,
                heatMeterReplacement.OldMeterValue,
                heatMeterReplacement.ReplacedAtUtc);
            return NoContent();
        }
    }
}
