using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LicenseManagerBackend.Application.Interfaces;
using System.Collections.Generic;
using LicenseManagerBackend.Application.Authorization;
using Microsoft.AspNetCore.Http;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages client serial numbers.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Serial Numbers")]
    public class ClientSerialNumbersController : ControllerBase
    {
        private readonly IClientSerialNumberService _service;

        public ClientSerialNumbersController(IClientSerialNumberService service)
        {
            _service = service;
        }

        /// <summary>
        /// Gets a paginated list of client serial numbers.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated serial numbers.</response>
        [HttpGet("paged")]
        [HasPermission("SerialNumbers.View")]
        [ProducesResponseType(typeof(PagedResponseDto<ClientSerialNumberResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] SerialNumberPagedRequest request)
        {
            var paged = await _service.GetPagedAsync(request);
            return Ok(paged);
        }

        /// <summary>
        /// Gets all serial numbers without pagination.
        /// </summary>
        /// <response code="200">Returns a list of all serial numbers.</response>
        [HttpGet]
        [HasPermission("SerialNumbers.View")]
        [ProducesResponseType(typeof(IEnumerable<ClientSerialNumberResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var list = await _service.GetAllAsync();
            return Ok(list);
        }

        /// <summary>
        /// Gets a serial number by its unique identifier.
        /// </summary>
        /// <param name="id">The serial number ID.</param>
        /// <response code="200">Returns the serial number details.</response>
        /// <response code="404">If the serial number is not found.</response>
        [HttpGet("{id}")]
        [HasPermission("SerialNumbers.View")]
        [ProducesResponseType(typeof(ClientSerialNumberResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(long id)
        {
            var s = await _service.GetByIdAsync(id);
            if (s == null) return NotFound();
            return Ok(s);
        }



        /// <summary>
        /// Gets the audit events for a specific serial number.
        /// </summary>
        /// <param name="id">The serial number ID.</param>
        /// <response code="200">Returns the events.</response>
        [HttpGet("{id}/events")]
        [HasPermission("SerialNumbers.ViewEvents")]
        [ProducesResponseType(typeof(IEnumerable<SerialNumberEventDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetEvents(long id)
        {
            var events = await _service.GetEventsAsync(id);
            return Ok(events);
        }
        /// <summary>
        /// Gets statistics for serial numbers.
        /// </summary>
        /// <response code="200">Returns serial number statistics.</response>
        [HttpGet("stats")]
        [HasPermission("SerialNumbers.View")]
        [ProducesResponseType(typeof(SerialNumberStatsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _service.GetStatsAsync();
            return Ok(stats);
        }
    }
}


