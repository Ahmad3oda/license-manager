using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Services
{
    public class PermissionService : IPermissionService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository;

        public PermissionService(IUserRepository userRepository, IRoleRepository roleRepository, IPermissionRepository permissionRepository)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _permissionRepository = permissionRepository;
        }

        public async Task<bool> UserHasPermissionAsync(Guid userId, string permission)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            
            // Check if user exists and is not soft deleted (query filter handles this, so if null, they don't exist or are deleted)
            if (user == null || user.IsDeleted)
                return false;

            var role = await _roleRepository.GetRoleWithPermissionsAsync(user.RoleId);
            if (role == null) return false;

            return role.RolePermissions.Any(rp => rp.Permission.Name == permission);
        }

        public async Task<List<string>> GetUserPermissionsAsync(Guid userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
                return new List<string>();

            var role = await _roleRepository.GetRoleWithPermissionsAsync(user.RoleId);
            if (role == null) return new List<string>();

            return role.RolePermissions.Select(rp => rp.Permission.Name).ToList();
        }

        public async Task<IEnumerable<Permission>> GetAllPermissionsAsync()
        {
            return await _permissionRepository.GetAllAsync();
        }


    }
}

