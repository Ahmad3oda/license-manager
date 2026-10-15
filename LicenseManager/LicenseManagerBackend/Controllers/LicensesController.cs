using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LicenseManagerBackend.Application.Authorization;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages issued licenses and their lifecycle.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Licenses")]
    [Authorize]
    public class LicensesController : ControllerBase
    {
        private readonly ILicenseService _licenseService;

        public LicensesController(ILicenseService licenseService)
        {
            _licenseService = licenseService;
        }

        /// <summary>
        /// Gets a paginated list of licenses.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated licenses.</response>
        [HttpGet("paged")]
        [HasPermission("Licenses.View")]
        [ProducesResponseType(typeof(PagedResponseDto<IssuedLicenseResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] LicensePagedRequest request)
        {
            var result = await _licenseService.GetPagedLicensesAsync(request);
            return Ok(result);
        }

        /// <summary>
        /// Binds a license to a client machine.
        /// </summary>
        /// <remarks>This endpoint is publicly accessible and is called by the client application to activate the license on their machine.</remarks>
        /// <param name="request">The activation key and machine fingerprint.</param>
        /// <response code="200">Returns the bound license details including the signed license payload.</response>
        /// <response code="400">If the input is invalid or binding fails.</response>
        [HttpPost("bind")]
        [AllowAnonymous]
        [EnableRateLimiting("ClientRequestPolicy")]
        [ProducesResponseType(typeof(LicensePayloadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> BindLicense([FromBody] BindLicenseRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ActivationKey) || string.IsNullOrWhiteSpace(request.MachineFingerprint))
            {
                return BadRequest(new { message = "ActivationKey and MachineFingerprint are required." });
            }

            try
            {
                var payload = await _licenseService.BindLicenseAsync(request.ActivationKey, request.MachineFingerprint);
                return Ok(payload);
            }
            catch (System.Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Gets the audit events for a specific license.
        /// </summary>
        /// <param name="id">The license ID.</param>
        /// <response code="200">Returns the events.</response>
        [HttpGet("{id}/events")]
        [HasPermission("Licenses.ViewEvents")]
        [ProducesResponseType(typeof(IEnumerable<LicenseEventDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetEvents(long id)
        {
            var events = await _licenseService.GetEventsAsync(id);
            return Ok(events);
        }

        /// <summary>
        /// Changes the status of a license.
        /// </summary>
        /// <param name="id">The license ID.</param>
        /// <param name="request">The new status.</param>
        /// <response code="200">Successfully updated the license status.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{id}/status")]
        [HasPermission("Licenses.ChangeStatus")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ChangeStatus(long id, [FromBody] ChangeLicenseStatusRequest request)
        {
            try
            {
                await _licenseService.ChangeStatusAsync(id, request.Status, request.Reason);
                return Ok(new { message = "License status updated successfully." });
            }
            catch (System.Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Gets the contract details associated with a license.
        /// </summary>
        /// <param name="id">The license ID.</param>
        /// <response code="200">Returns the contract details.</response>
        /// <response code="400">If there was an error retrieving the contract.</response>
        [HttpGet("{id}/contract")]
        [HasPermission("Contracts.View")]
        [ProducesResponseType(typeof(ContractResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetContract(long id)
        {
            try
            {
                var contract = await _licenseService.GetContractAsync(id);
                return Ok(contract);
            }
            catch (System.Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Updates the contract details for a license.
        /// </summary>
        /// <param name="id">The license ID.</param>
        /// <param name="dto">The updated contract details.</param>
        /// <response code="200">Successfully updated the contract.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{id}/contract")]
        [HasPermission("Licenses.EditContract")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateContract(long id, [FromBody] UpdateContractRequestDto dto)
        {
            try
            {
                await _licenseService.UpdateContractAsync(id, dto);
                return Ok(new { message = "Contract updated successfully." });
            }
            catch (System.Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Gets statistics for licenses.
        /// </summary>
        /// <response code="200">Returns license statistics.</response>
        [HttpGet("stats")]
        [HasPermission("Licenses.View")]
        [ProducesResponseType(typeof(LicenseStatsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _licenseService.GetStatsAsync();
            return Ok(stats);
        }

        /// <summary>
        /// Downloads the generated license file.
        /// </summary>
        /// <param name="id">The license ID.</param>
        /// <response code="200">Returns the license file.</response>
        /// <response code="400">If there was an error downloading the license.</response>
        [HttpGet("{id}/download")]
        [HasPermission("Licenses.Download")]
        [EnableRateLimiting("ClientRequestPolicy")]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DownloadLicense(long id)
        {
            try
            {
                var result = await _licenseService.DownloadLicenseAsync(id);
                return File(result.FileContents, "application/octet-stream", result.FileName);
            }
            catch (System.Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }

    public class ChangeLicenseStatusRequest
    {
        public string Status { get; set; } = string.Empty;
        
        [System.ComponentModel.DataAnnotations.RegularExpression(@"^[^<>]*$", ErrorMessage = "Reason cannot contain HTML tags.")]
        public string? Reason { get; set; }
    }

    public class BindLicenseRequest
    {
        public string ActivationKey { get; set; } = string.Empty;
        public string MachineFingerprint { get; set; } = string.Empty;
    }
}


