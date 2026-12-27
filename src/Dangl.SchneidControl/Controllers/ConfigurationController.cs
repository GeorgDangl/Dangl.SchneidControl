using Dangl.Data.Shared;
using Dangl.SchneidControl.Configuration;
using Dangl.SchneidControl.Models.Enums;
using Dangl.SchneidControl.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Net;

namespace Dangl.SchneidControl.Controllers
{
    [ApiController]
    [Authorize(Policy = AuthenticationConstants.WritePolicy)]
    [Route("/api/config")]
    public class ConfigurationController : ControllerBase
    {
        private readonly ISchneidWriteRepository _schneidWriteRepository;
        private readonly ILogger<ConfigurationController> _logger;

        public ConfigurationController(
            ISchneidWriteRepository schneidWriteRepository,
            ILogger<ConfigurationController> logger)
        {
            _schneidWriteRepository = schneidWriteRepository;
            _logger = logger;
        }

        [HttpPost("transfer-station-mode")]
        [ProducesResponseType(typeof(ApiError), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        public async Task<IActionResult> SetTransferStationModeAsync([FromQuery] TransferStationStatus transferStationMode)
        {
            if (!Enum.IsDefined(transferStationMode))
            {
                return BadRequest(new ApiError($"Invalid enum value given for {nameof(transferStationMode)}"));
            }

            var repoResult = await _schneidWriteRepository.SetTransferStationModeAsync(transferStationMode);
            if (!repoResult.IsSuccess)
            {
                return BadRequest(new ApiError(repoResult.ErrorMessage));
            }

            _logger.LogInformation(
                "Control operation succeeded: actor={Actor}, authenticationType={AuthenticationType}, operation={Operation}, register={Register}, value={Value}",
                User.GetAuditIdentifier(),
                User.Identity?.AuthenticationType ?? "disabled",
                "SetTransferStationMode",
                215,
                (int)transferStationMode);
            return NoContent();
        }

        [HttpPost("target-boiler-temperature")]
        [ProducesResponseType(typeof(ApiError), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        public async Task<IActionResult> SetTargetBoilerTemperatureAsync([FromQuery] int targetTemperature)
        {
            var repoResult = await _schneidWriteRepository.SetTargetBoilerTemperatureAsync(targetTemperature);
            if (!repoResult.IsSuccess)
            {
                return BadRequest(new ApiError(repoResult.ErrorMessage));
            }

            _logger.LogInformation(
                "Control operation succeeded: actor={Actor}, authenticationType={AuthenticationType}, operation={Operation}, register={Register}, value={Value}",
                User.GetAuditIdentifier(),
                User.Identity?.AuthenticationType ?? "disabled",
                "SetTargetBoilerTemperature",
                80,
                targetTemperature);
            return NoContent();
        }

        [HttpPost("target-buffer-temperature")]
        [ProducesResponseType(typeof(ApiError), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        public async Task<IActionResult> SetTargetBufferTopTemperatureAsync([FromQuery] int targetTemperature)
        {
            var repoResult = await _schneidWriteRepository.SetTargetBufferTopTemperatureAsync(targetTemperature);
            if (!repoResult.IsSuccess)
            {
                return BadRequest(new ApiError(repoResult.ErrorMessage));
            }

            _logger.LogInformation(
                "Control operation succeeded: actor={Actor}, authenticationType={AuthenticationType}, operation={Operation}, register={Register}, value={Value}",
                User.GetAuditIdentifier(),
                User.Identity?.AuthenticationType ?? "disabled",
                "SetTargetBufferTemperature",
                55,
                targetTemperature);
            return NoContent();
        }
    }
}
