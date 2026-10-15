using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using LicenseManagerBackend.Application.Authorization;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages system roles and their assigned permissions.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Administration")]
    public class RolesController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RolesController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        /// <summary>
        /// Creates a new role with specific permissions.
        /// </summary>
        /// <param name="request">The role details and permissions.</param>
        /// <response code="201">Returns the newly created role.</response>
        /// <response code="400">If the input is invalid or role code already exists.</response>
        [HttpPost]
        [HasPermission("Roles.Create")]
        [ProducesResponseType(typeof(RoleResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequestDto request)
        {
            try
            {
                var role = await _roleService.CreateRoleAsync(request);
                return CreatedAtAction(nameof(GetRole), new { code = role.Code }, role);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Gets a role by its unique code.
        /// </summary>
        /// <param name="code">The role code.</param>
        /// <response code="200">Returns the role details.</response>
        /// <response code="404">If the role is not found.</response>
        [HttpGet("{code}")]
        [HasPermission("Roles.View")]
        [ProducesResponseType(typeof(RoleResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetRole(string code)
        {
            var role = await _roleService.GetRoleByCodeAsync(code);
            if (role == null) return NotFound();
            return Ok(role);
        }

        /// <summary>
        /// Gets all system roles without pagination.
        /// </summary>
        /// <response code="200">Returns a list of all roles.</response>
        [HttpGet]
        [HasPermission("Roles.View")]
        [ProducesResponseType(typeof(IEnumerable<RoleResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllRoles()
        {
            var roles = await _roleService.GetAllRolesAsync();
            return Ok(roles);
        }

        /// <summary>
        /// Gets a paginated list of system roles.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated roles.</response>
        [HttpGet("paged")]
        [HasPermission("Roles.View")]
        [ProducesResponseType(typeof(PagedResponseDto<RoleResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] RolePagedRequest request)
        {
            var result = await _roleService.GetPagedAsync(request);
            return Ok(result);
        }

        /// <summary>
        /// Updates an existing system role and its permissions.
        /// </summary>
        /// <param name="code">The role code.</param>
        /// <param name="request">The updated role details.</param>
        /// <response code="200">Returns the updated role details.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{code}")]
        [HasPermission("Roles.Edit")]
        [ProducesResponseType(typeof(RoleResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateRole(string code, [FromBody] UpdateRoleRequestDto request)
        {
            try
            {
                var role = await _roleService.UpdateRoleAsync(code, request);
                return Ok(role);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }



    }
}


