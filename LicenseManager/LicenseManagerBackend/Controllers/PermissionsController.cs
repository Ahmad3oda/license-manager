using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages system permissions available for roles.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Administration")]
    public class PermissionsController : ControllerBase
    {
        private readonly IPermissionService _permissionService;

        public PermissionsController(IPermissionService permissionService)
        {
            _permissionService = permissionService;
        }

        /// <summary>
        /// Gets all system permissions.
        /// </summary>
        /// <response code="200">Returns a list of all available permissions.</response>
        [HttpGet]
        [HasPermission("Permissions.View")]
        [ProducesResponseType(typeof(IEnumerable<PermissionResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllPermissions()
        {
            var permissions = await _permissionService.GetAllPermissionsAsync();
            return Ok(permissions);
        }


    }
}


