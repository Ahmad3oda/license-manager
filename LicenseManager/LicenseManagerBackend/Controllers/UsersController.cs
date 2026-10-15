using LicenseManagerBackend.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Claims;
using LicenseManagerBackend.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages system users.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Administration")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        public UsersController(IUserService userService)
        {
            _userService = userService;
        }
        /// <summary>
        /// Creates a new system user.
        /// </summary>
        /// <param name="request">The user details.</param>
        /// <response code="201">Returns the newly created user.</response>
        /// <response code="400">If the input is invalid or email already exists.</response>
        [HttpPost]
        [HasPermission("Users.Create")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequestDto request)
        {
            try
            {
                var callerRole = User.FindFirstValue(ClaimTypes.Role) ?? "";
                var user = await _userService.CreateUserAsync(request, callerRole);
                return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        /// <summary>
        /// Gets a user by their unique identifier.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        /// <response code="200">Returns the user details.</response>
        /// <response code="404">If the user is not found.</response>
        [HttpGet("{id}")]
        [HasPermission("Users.View")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetUser(Guid id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound();
            return Ok(user);
        }
        /// <summary>
        /// Gets top-level statistics for users.
        /// </summary>
        /// <response code="200">Returns the user statistics.</response>
        [HttpGet("stats")]
        [HasPermission("Users.View")]
        [ProducesResponseType(typeof(UserStatsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _userService.GetStatsAsync();
            return Ok(stats);
        }
        /// <summary>
        /// Gets all system users without pagination.
        /// </summary>
        /// <response code="200">Returns a list of all users.</response>
        [HttpGet]
        [HasPermission("Users.View")]
        [ProducesResponseType(typeof(IEnumerable<UserResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }
        /// <summary>
        /// Gets a paginated list of system users.
        /// </summary>
        /// <param name="request">Pagination and sorting parameters.</param>
        /// <response code="200">Returns the paginated users.</response>
        [HttpGet("paged")]
        [HasPermission("Users.View")]
        [ProducesResponseType(typeof(PagedResponseDto<UserResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPaged([FromQuery] UserPagedRequest request)
        {
            // ASP.NET Core maps JWT "sub" → ClaimTypes.NameIdentifier
            var subClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(subClaim, out var currentUserId))
                request.CurrentUserId = currentUserId;
            var result = await _userService.GetPagedAsync(request);
            return Ok(result);
        }
        /// <summary>
        /// Updates an existing system user.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        /// <param name="request">The updated user details.</param>
        /// <response code="200">Returns the updated user details.</response>
        /// <response code="400">If the input is invalid.</response>
        [HttpPut("{id}")]
        [HasPermission("Users.Edit")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequestDto request)
        {
            try
            {
                var subClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                Guid.TryParse(subClaim, out var callerId);
                var callerRole = User.FindFirstValue(ClaimTypes.Role) ?? "";
                var user = await _userService.UpdateUserAsync(id, request, callerRole, callerId);
                return Ok(user);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        /// <summary>
        /// Deletes a system user.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        /// <response code="204">Successfully deleted the user.</response>
        /// <response code="400">If there was an error during deletion.</response>
        [HttpDelete("{id}")]
        [HasPermission("Users.Delete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            try
            {
                // ASP.NET Core maps JWT "sub" → ClaimTypes.NameIdentifier
                var subClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(subClaim, out var callerId))
                    return BadRequest(new { message = "Unable to identify caller identity." });
                var callerRole = User.FindFirstValue(ClaimTypes.Role) ?? "";
                await _userService.DeleteUserAsync(id, callerId, callerRole);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        /// <summary>
        /// Reactivates a deactivated system user.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        /// <response code="204">Successfully reactivated the user.</response>
        /// <response code="400">If there was an error during reactivation.</response>
        [HttpPut("{id}/reactivate")]
        [HasPermission("Users.Edit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ReactivateUser(Guid id)
        {
            try
            {
                var callerRole = User.FindFirstValue(ClaimTypes.Role) ?? "";
                await _userService.ReactivateUserAsync(id, callerRole);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        /// <summary>
        /// Forces a user to log out by revoking all their refresh tokens.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        /// <response code="204">Successfully revoked tokens.</response>
        /// <response code="400">If there was an error during revocation.</response>
        [HttpPost("{id}/force-logout")]
        [HasPermission("Users.Edit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ForceLogout(Guid id)
        {
            try
            {
                await _userService.ForceLogoutAsync(id);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
