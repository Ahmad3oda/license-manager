using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LicenseManagerBackend.Application.Authorization;
using Microsoft.AspNetCore.Http;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages templates used to generate contracts for products.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Contract Templates")]
    [Authorize]
    public class ContractTemplatesController : ControllerBase
    {
        private readonly IContractTemplateService _contractTemplateService;

        public ContractTemplatesController(IContractTemplateService contractTemplateService)
        {
            _contractTemplateService = contractTemplateService;
        }

        /// <summary>
        /// Gets a paginated list of contract templates.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated contract templates.</response>
        [HttpGet("paged")]
        [HasPermission("ContractTemplates.View")]
        [ProducesResponseType(typeof(PagedResponseDto<ContractTemplateResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] ContractTemplatePagedRequest request)
        {
            var result = await _contractTemplateService.GetPagedAsync(request);
            return Ok(result);
        }

        /// <summary>
        /// Gets all contract templates, optionally filtered by product.
        /// </summary>
        /// <param name="productId">Optional product ID to filter templates by.</param>
        /// <response code="200">Returns a list of all matching contract templates.</response>
        [HttpGet]
        [HasPermission("ContractTemplates.View")]
        [ProducesResponseType(typeof(IEnumerable<ContractTemplateResponseDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<ContractTemplateResponseDto>>> GetAll([FromQuery] long? productId)
        {
            var templates = await _contractTemplateService.GetAllAsync(productId);
            return Ok(templates);
        }

        /// <summary>
        /// Gets a contract template by its unique identifier.
        /// </summary>
        /// <param name="id">The template ID.</param>
        /// <response code="200">Returns the template details.</response>
        /// <response code="404">If the template is not found.</response>
        [HttpGet("{id}")]
        [HasPermission("ContractTemplates.View")]
        [ProducesResponseType(typeof(ContractTemplateResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ContractTemplateResponseDto>> GetById(long id)
        {
            var template = await _contractTemplateService.GetByIdAsync(id);
            if (template == null) return NotFound();
            return Ok(template);
        }

        /// <summary>
        /// Creates a new contract template.
        /// </summary>
        /// <param name="dto">The template details.</param>
        /// <response code="201">Returns the newly created template.</response>
        /// <response code="400">If the input is invalid or product not found.</response>
        [HttpPost]
        [HasPermission("ContractTemplates.Create")]
        [ProducesResponseType(typeof(ContractTemplateResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ContractTemplateResponseDto>> Create(CreateContractTemplateRequestDto dto)
        {
            try
            {
                var template = await _contractTemplateService.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = template.Id }, template);
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing contract template.
        /// </summary>
        /// <param name="id">The template ID.</param>
        /// <param name="dto">The updated template details.</param>
        /// <response code="200">Returns the updated template.</response>
        /// <response code="404">If the template is not found.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{id}")]
        [HasPermission("ContractTemplates.Edit")]
        [ProducesResponseType(typeof(ContractTemplateResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ContractTemplateResponseDto>> Update(long id, UpdateContractTemplateRequestDto dto)
        {
            try
            {
                var template = await _contractTemplateService.UpdateAsync(id, dto);
                return Ok(template);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }


        /// <summary>
        /// Deletes a contract template.
        /// </summary>
        /// <param name="id">The template ID.</param>
        /// <response code="204">If the template is successfully deleted.</response>
        /// <response code="404">If the template is not found.</response>
        /// <response code="400">If the template cannot be deleted.</response>
        [HttpDelete("{id}")]
        [HasPermission("ContractTemplates.Delete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                await _contractTemplateService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

    }
}


