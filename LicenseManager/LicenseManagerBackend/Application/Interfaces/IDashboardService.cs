using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetDashboardStatsAsync();
    }

    public class DashboardStatsDto
    {
        public int TotalClients { get; set; }
        public int TotalProducts { get; set; }
        public int TotalSerialNumbers { get; set; }
        public int TotalLicenseRequests { get; set; }
        public int TotalLicenses { get; set; }
        public int TotalContractTemplates { get; set; }
        public int TotalContracts { get; set; }
    }
}
