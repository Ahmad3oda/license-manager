using System;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IPermissionAuthorizationService
    {
        Task<bool> HasPermissionAsync(Guid userId, string permissionName);
    }
}
