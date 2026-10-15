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
    /// Manages software products available for licensing.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Products")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _service;

        public ProductsController(IProductService service)
        {
            _service = service;
        }

        /// <summary>
        /// Gets a paginated list of products.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated products.</response>
        [HttpGet("paged")]
        [HasPermission("Products.View")]
        [ProducesResponseType(typeof(PagedResponseDto<ProductResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] ProductPagedRequest request)
        {
            var paged = await _service.GetPagedAsync(request);
            return Ok(paged);
        }

        /// <summary>
        /// Gets all products without pagination.
        /// </summary>
        /// <response code="200">Returns a list of all products.</response>
        [HttpGet]
        [HasPermission("Products.View")]
        [ProducesResponseType(typeof(IEnumerable<ProductResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var products = await _service.GetAllAsync();
            return Ok(products);
        }

        /// <summary>
        /// Gets a product by its unique identifier.
        /// </summary>
        /// <param name="id">The product ID.</param>
        /// <response code="200">Returns the product details.</response>
        /// <response code="404">If the product is not found.</response>
        [HttpGet("{id}")]
        [HasPermission("Products.View")]
        [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(long id)
        {
            var p = await _service.GetByIdAsync(id);
            if (p == null) return NotFound();
            return Ok(p);
        }

        /// <summary>
        /// Creates a new product.
        /// </summary>
        /// <param name="dto">The product details.</param>
        /// <response code="201">Returns the newly created product.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPost]
        [HasPermission("Products.Create")]
        [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] CreateProductRequestDto dto)
        {
            try
            {
                var created = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.ProductId }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing product.
        /// </summary>
        /// <param name="id">The product ID.</param>
        /// <param name="dto">The updated product details.</param>
        /// <response code="204">Successfully updated the product.</response>
        /// <response code="404">If the product is not found.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{id}")]
        [HasPermission("Products.Edit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(long id, [FromBody] UpdateProductRequestDto dto)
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
        /// Gets statistics for products.
        /// </summary>
        /// <response code="200">Returns product statistics.</response>
        [HttpGet("stats")]
        [HasPermission("Products.View")]
        [ProducesResponseType(typeof(ProductStatsResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _service.GetStatsAsync();
            return Ok(stats);
        }

        /// <summary>
        /// Deletes a product if it has not been used.
        /// </summary>
        /// <param name="id">The product ID.</param>
        /// <response code="204">Successfully deleted the product.</response>
        /// <response code="404">If the product is not found.</response>
        /// <response code="400">If the product cannot be deleted.</response>
        [HttpDelete("{id}")]
        [HasPermission("Products.Delete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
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
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}


