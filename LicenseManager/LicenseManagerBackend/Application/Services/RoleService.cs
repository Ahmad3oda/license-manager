using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using LicenseManagerBackend.Application.BackgroundServices;

namespace LicenseManagerBackend.Application.Services
{
    public class RoleService : IRoleService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository;
        private readonly TokenRevocationChannel _revocationChannel;

        public RoleService(IRoleRepository roleRepository, IPermissionRepository permissionRepository, TokenRevocationChannel revocationChannel)
        {
            _roleRepository = roleRepository;
            _permissionRepository = permissionRepository;
            _revocationChannel = revocationChannel;
        }

        public async Task<RoleResponseDto> CreateRoleAsync(CreateRoleRequestDto request)
        {
            var existingRole = await _roleRepository.GetByCodeAsync(request.Code);
            if (existingRole != null)
                throw new Exception("Role code already exists.");

            var role = new Role
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Code = request.Code,
                Description = request.Description
            };

            await _roleRepository.AddAsync(role);
            await _roleRepository.SaveChangesAsync();

            return new RoleResponseDto(role.Code, role.Name, role.Description, 0, new List<PermissionResponseDto>());
        }

        public async Task<RoleResponseDto?> GetRoleByCodeAsync(string code)
        {
            var role = await _roleRepository.GetRoleWithPermissionsByCodeAsync(code);
            if (role == null) return null;

            var permissions = role.RolePermissions.Select(rp => new PermissionResponseDto(rp.Permission.Id, rp.Permission.Name, rp.Permission.Description));
            return new RoleResponseDto(role.Code, role.Name, role.Description, role.Users.Count, permissions);
        }

        public async Task<IEnumerable<RoleResponseDto>> GetAllRolesAsync()
        {
            var roles = await _roleRepository.GetAllAsync();
            var dtos = new List<RoleResponseDto>();
            foreach (var role in roles)
            {
                // Fetch with permissions for completeness
                var r = await _roleRepository.GetRoleWithPermissionsAsync(role.Id);
                if (r != null)
                {
                    var permissions = r.RolePermissions.Select(rp => new PermissionResponseDto(rp.Permission.Id, rp.Permission.Name, rp.Permission.Description));
                    dtos.Add(new RoleResponseDto(r.Code, r.Name, r.Description, r.Users.Count, permissions));
                }
            }
            return dtos;
        }

        public async Task<PagedResponseDto<RoleResponseDto>> GetPagedAsync(RolePagedRequest request)
        {
            var result = await _roleRepository.GetPagedAsync(request);
            var dtos = new List<RoleResponseDto>();

            foreach (var role in result.Items)
            {
                var r = await _roleRepository.GetRoleWithPermissionsAsync(role.Id);
                if (r != null)
                {
                    var permissions = r.RolePermissions.Select(rp => new PermissionResponseDto(rp.Permission.Id, rp.Permission.Name, rp.Permission.Description));
                    dtos.Add(new RoleResponseDto(r.Code, r.Name, r.Description, r.Users.Count, permissions));
                }
            }

            return new PagedResponseDto<RoleResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = dtos
            };
        }

        public async Task<RoleResponseDto> UpdateRoleAsync(string code, UpdateRoleRequestDto request)
        {
            var role = await _roleRepository.GetRoleWithPermissionsByCodeAsync(code);
            if (role == null)
                throw new Exception("Role not found.");

            role.Description = request.Description;

            var requestedPermissionIds = request.Permissions ?? new List<Guid>();

            // Remove permissions that are no longer requested
            var toRemove = role.RolePermissions
                .Where(rp => !requestedPermissionIds.Contains(rp.PermissionId))
                .ToList();
            foreach (var rp in toRemove)
                role.RolePermissions.Remove(rp);

            // Add permissions that are newly requested
            var existingPermissionIds = role.RolePermissions.Select(rp => rp.PermissionId).ToHashSet();
            foreach (var pId in requestedPermissionIds)
            {
                if (!existingPermissionIds.Contains(pId))
                {
                    var permission = await _permissionRepository.GetByIdAsync(pId);
                    if (permission != null)
                    {
                        role.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
                    }
                }
            }

            _roleRepository.Update(role);
            await _roleRepository.SaveChangesAsync();

            bool permissionsChanged = toRemove.Any() || requestedPermissionIds.Except(existingPermissionIds).Any();
            if (permissionsChanged)
            {
                await _revocationChannel.AddRevocationEventAsync(new TokenRevocationMessage { RoleId = role.Id });
            }

            var permissions = role.RolePermissions.Select(rp => new PermissionResponseDto(rp.Permission.Id, rp.Permission.Name, rp.Permission.Description));
            return new RoleResponseDto(role.Code, role.Name, role.Description, role.Users.Count, permissions);
        }




    }
}


