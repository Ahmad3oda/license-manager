using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Logging;

namespace LicenseManagerBackend.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(AppDbContext context, ILogger<DashboardService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<DashboardStatsDto> GetDashboardStatsAsync()
        {
            try
            {
                return new DashboardStatsDto
                {
                    TotalClients = await _context.Clients.CountAsync(),
                    TotalProducts = await _context.Products.CountAsync(),
                    TotalSerialNumbers = await _context.ClientSerialNumbers.CountAsync(),
                    TotalLicenseRequests = await _context.LicenseRequests.CountAsync(),
                    TotalLicenses = await _context.IssuedLicenses.CountAsync(),
                    TotalContractTemplates = await _context.ContractTemplates.CountAsync(),
                    TotalContracts = await _context.Contracts.CountAsync()
                };
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve dashboard stats.");
                return new DashboardStatsDto();
            }
        }
    }
}
