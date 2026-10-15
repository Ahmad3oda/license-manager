using System.Threading.Tasks;
using System.Collections.Generic;
using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicenseRequestRepository : IGenericRepository<LicenseRequest>
    {
        Task<int> GetPendingCountAsync();
        Task<(IEnumerable<LicenseRequest> Items, int TotalCount)> GetPagedAsync(LicenseRequestPagedRequest request);
    }
}

