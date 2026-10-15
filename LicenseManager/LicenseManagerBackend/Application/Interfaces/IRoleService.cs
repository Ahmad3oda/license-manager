using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IRoleService
    {
        Task<RoleResponseDto> CreateRoleAsync(CreateRoleRequestDto request);
        Task<RoleResponseDto?> GetRoleByCodeAsync(string code);
        Task<IEnumerable<RoleResponseDto>> GetAllRolesAsync();
        Task<PagedResponseDto<RoleResponseDto>> GetPagedAsync(RolePagedRequest request);
        Task<RoleResponseDto> UpdateRoleAsync(string code, UpdateRoleRequestDto request);
    }
}


