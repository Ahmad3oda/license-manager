using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IPermissionService
    {
        Task<bool> UserHasPermissionAsync(Guid userId, string permission);
        Task<List<string>> GetUserPermissionsAsync(Guid userId);
        Task<IEnumerable<Domain.Entities.Permission>> GetAllPermissionsAsync();

    }
}

