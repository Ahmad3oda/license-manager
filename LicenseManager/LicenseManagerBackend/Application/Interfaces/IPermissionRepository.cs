using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IPermissionRepository : IGenericRepository<Permission>
    {
        Task<(IEnumerable<Permission> Items, int TotalCount)> GetPagedAsync(PermissionPagedRequest request);
    }
}

