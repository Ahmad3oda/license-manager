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
    /// Manages clients (organizations/customers).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Clients")]
    public class ClientsController : ControllerBase
    {
        private readonly IClientService _service;

        public ClientsController(IClientService service)
        {
            _service = service;
        }

        /// <summary>
        /// Gets a paginated list of clients.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated clients.</response>
        [HttpGet("paged")]
        [HasPermission("Clients.View")]
        [ProducesResponseType(typeof(PagedResponseDto<ClientResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] ClientPagedRequest request)
        {
            var paged = await _service.GetPagedAsync(request);
            return Ok(paged);
        }

        /// <summary>
        /// Gets all clients without pagination.
        /// </summary>
        /// <response code="200">Returns a list of all clients.</response>
        [HttpGet]
        [HasPermission("Clients.View")]
        [ProducesResponseType(typeof(IEnumerable<ClientResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var clients = await _service.GetAllAsync();
            return Ok(clients);
        }

        /// <summary>
        /// Gets a client by its unique identifier.
        /// </summary>
        /// <param name="id">The client ID.</param>
        /// <response code="200">Returns the client details.</response>
        /// <response code="404">If the client is not found.</response>
        [HttpGet("{id}")]
        [HasPermission("Clients.View")]
        [ProducesResponseType(typeof(ClientResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(long id)
        {
            var client = await _service.GetByIdAsync(id);
            if (client == null) return NotFound();
            return Ok(client);
        }

        /// <summary>
        /// Creates a new client.
        /// </summary>
        /// <param name="dto">The client details.</param>
        /// <response code="201">Returns the newly created client.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPost]
        [HasPermission("Clients.Create")]
        [ProducesResponseType(typeof(ClientResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] CreateClientRequestDto dto)
        {
            try
            {
                var created = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.ClientId }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing client.
        /// </summary>
        /// <param name="id">The client ID.</param>
        /// <param name="dto">The updated client details.</param>
        /// <response code="204">Successfully updated the client.</response>
        /// <response code="404">If the client is not found.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{id}")]
        [HasPermission("Clients.Edit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(long id, [FromBody] UpdateClientRequestDto dto)
        {
            try
            {
                await _service.UpdateAsync(id, dto);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Soft-deletes a client.
        /// </summary>
        /// <param name="id">The client ID.</param>
        /// <response code="204">Successfully deleted the client.</response>
        /// <response code="404">If the client is not found.</response>
        [HttpDelete("{id}")]
        [HasPermission("Clients.Delete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                await _service.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        /// <summary>
        /// Reactivates a soft-deleted client.
        /// </summary>
        /// <param name="id">The client ID.</param>
        /// <response code="204">Successfully reactivated the client.</response>
        /// <response code="404">If the client is not found.</response>
        [HttpPut("{id}/reactivate")]
        [HasPermission("Clients.Reactivate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Reactivate(long id)
        {
            try
            {
                await _service.ReactivateAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }


        /// <summary>
        /// Gets statistics for clients.
        /// </summary>
        /// <response code="200">Returns client statistics.</response>
        [HttpGet("stats")]
        [HasPermission("Clients.View")]
        [ProducesResponseType(typeof(ClientStatsResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _service.GetStatsAsync();
            return Ok(stats);
        }
    }
}


