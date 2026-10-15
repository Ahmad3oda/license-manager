using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LicenseManagerBackend.Application.Interfaces;
using System.Collections.Generic;
using LicenseManagerBackend.Application.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages requests for new licenses submitted by clients.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("License Requests")]
    public class LicenseRequestsController : ControllerBase
    {
        private readonly ILicenseRequestService _service;

        public LicenseRequestsController(ILicenseRequestService service)
        {
            _service = service;
        }

        /// <summary>
        /// Gets a paginated list of license requests.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated license requests.</response>
        [HttpGet("paged")]
        [HasPermission("LicenseRequests.View")]
        [ProducesResponseType(typeof(PagedResponseDto<LicenseRequestResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] LicenseRequestPagedRequest request)
        {
            var paged = await _service.GetPagedAsync(request);
            return Ok(paged);
        }

        /// <summary>
        /// Gets all license requests without pagination.
        /// </summary>
        /// <response code="200">Returns a list of all license requests.</response>
        [HttpGet]
        [HasPermission("LicenseRequests.View")]
        [ProducesResponseType(typeof(IEnumerable<LicenseRequestResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var list = await _service.GetAllAsync();
            return Ok(list);
        }

        /// <summary>
        /// Gets a license request by its unique identifier.
        /// </summary>
        /// <param name="id">The request ID.</param>
        /// <response code="200">Returns the license request details.</response>
        /// <response code="404">If the request is not found.</response>
        [HttpGet("{id}")]
        [HasPermission("LicenseRequests.View")]
        [ProducesResponseType(typeof(LicenseRequestResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(long id)
        {
            var r = await _service.GetByIdAsync(id);
            if (r == null) return NotFound();
            return Ok(r);
        }

        /// <summary>
        /// Gets the existing contract information for a renewal request.
        /// </summary>
        /// <param name="id">The request ID.</param>
        /// <response code="200">Returns the renewal context details.</response>
        /// <response code="404">If the request is not found or is not a renewal.</response>
        [HttpGet("{id}/renewal-context")]
        [HasPermission("LicenseRequests.View")]
        [ProducesResponseType(typeof(RenewalContextDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetRenewalContext(long id)
        {
            var ctx = await _service.GetRenewalContextAsync(id);
            if (ctx == null) return NotFound();
            return Ok(ctx);
        }

        /// <summary>
        /// Registers a new license request from a client machine.
        /// </summary>
        /// <remarks>This endpoint is publicly accessible and typically called by the client application to request a license.</remarks>
        /// <param name="dto">The license request details.</param>
        /// <response code="200">Returns the newly created request.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting("ClientRequestPolicy")]
        [ProducesResponseType(typeof(LicenseRequestResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterLicenseRequestDto dto)
        {
            try
            {
                var connectionId = Request.Headers["X-Connection-Id"].ToString();
                var created = await _service.RegisterAsync(dto, string.IsNullOrEmpty(connectionId) ? null : connectionId);
                return Ok(created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }





        /// <summary>
        /// Approves a license request, generating a new license.
        /// </summary>
        /// <param name="id">The license request ID.</param>
        /// <param name="dto">Approval details.</param>
        /// <response code="200">Successfully approved the request.</response>
        /// <response code="404">If the request is not found.</response>
        /// <response code="400">If the request cannot be approved.</response>
        [HttpPost("{id}/approve")]
        [HasPermission("LicenseRequests.Approve")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Approve(long id, [FromBody] ApproveLicenseRequestDto dto)
        {
            try
            {
                await _service.ApproveAsync(id, dto);
                return Ok();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Rejects a license request.
        /// </summary>
        /// <param name="id">The license request ID.</param>
        /// <param name="dto">Rejection details including reason.</param>
        /// <response code="200">Successfully rejected the request.</response>
        /// <response code="404">If the request is not found.</response>
        /// <response code="400">If the request cannot be rejected.</response>
        [HttpPost("{id}/reject")]
        [HasPermission("LicenseRequests.Reject")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Reject(long id, [FromBody] RejectLicenseRequestDto dto)
        {
            try
            {
                await _service.RejectAsync(id, dto.Reason);
                return Ok();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        /// <summary>
        /// Gets statistics for license requests.
        /// </summary>
        /// <response code="200">Returns license request statistics.</response>
        [HttpGet("stats")]
        [HasPermission("LicenseRequests.View")]
        [ProducesResponseType(typeof(LicenseRequestStatsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _service.GetStatsAsync();
            return Ok(stats);
        }

        /// <summary>
        /// Gets the count of pending license requests.
        /// </summary>
        /// <response code="200">Returns the pending count.</response>
        [HttpGet("pending-count")]
        [HasPermission("LicenseRequests.View")]
        [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPendingCount()
        {
            var count = await _service.GetPendingCountAsync();
            return Ok(count);
        }

        /// <summary>
        /// Gets the audit events for a specific license request.
        /// </summary>
        /// <param name="id">The request ID.</param>
        /// <response code="200">Returns the events.</response>
        [HttpGet("{id}/events")]
        [HasPermission("LicenseRequests.ViewEvents")]
        [ProducesResponseType(typeof(IEnumerable<LicenseRequestEventDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetEvents(long id)
        {
            var events = await _service.GetEventsAsync(id);
            return Ok(events);
        }
    }

    public class RejectLicenseRequestDto
    {
        [System.ComponentModel.DataAnnotations.RegularExpression(@"^[^<>]*$", ErrorMessage = "Reason cannot contain HTML tags.")]
        public string Reason { get; set; } = string.Empty;
    }
}


