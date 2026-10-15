using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IRoleRepository : IGenericRepository<Role>
    {
        Task<Role?> GetByNameAsync(string name);
        Task<Role?> GetByCodeAsync(string code);
        Task<bool> ExistsByCodeAsync(string code);
        Task<Role?> GetRoleWithPermissionsAsync(System.Guid id);
        Task<Role?> GetRoleWithPermissionsByCodeAsync(string code);
        Task<(IEnumerable<Role> Items, int TotalCount)> GetPagedAsync(RolePagedRequest request);
    }
}

