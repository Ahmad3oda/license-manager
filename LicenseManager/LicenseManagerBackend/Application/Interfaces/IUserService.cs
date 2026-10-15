using LicenseManagerBackend.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IUserService
    {
        Task<UserResponseDto> CreateUserAsync(CreateUserRequestDto request, string callerRole);
        Task<UserResponseDto?> GetUserByIdAsync(Guid id);
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();
        Task<PagedResponseDto<UserResponseDto>> GetPagedAsync(UserPagedRequest request);
        Task<UserResponseDto> UpdateUserAsync(Guid id, UpdateUserRequestDto request, string callerRole, Guid callerId);
        Task DeleteUserAsync(Guid id, Guid currentUserId, string callerRole);
        Task ReactivateUserAsync(Guid id, string callerRole);
        Task ForceLogoutAsync(Guid id);
        Task<UserStatsDto> GetStatsAsync();
    }
}
