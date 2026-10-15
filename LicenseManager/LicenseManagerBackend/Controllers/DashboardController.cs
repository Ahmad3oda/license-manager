using System.Threading.Tasks;
using LicenseManagerBackend.Application.Authorization;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Provides aggregate statistics and metrics for the dashboard.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        /// <summary>
        /// Gets the high-level dashboard statistics.
        /// </summary>
        /// <response code="200">Returns the dashboard statistics.</response>
        [HttpGet("stats")]
        [HasPermission("Dashboard.View")]
        [ProducesResponseType(typeof(DashboardStatsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _dashboardService.GetDashboardStatsAsync();
            return Ok(stats);
        }
    }
}

