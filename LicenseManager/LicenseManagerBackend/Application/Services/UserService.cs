using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.BackgroundServices;

namespace LicenseManagerBackend.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly TokenRevocationChannel _revocationChannel;
        public UserService(IUserRepository userRepository, IRoleRepository roleRepository, TokenRevocationChannel revocationChannel)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _revocationChannel = revocationChannel;
        }
        public async Task<UserResponseDto> CreateUserAsync(CreateUserRequestDto request, string callerRole)
        {
            var existingUser = await _userRepository.GetByEmailAsync(request.Email);
            if (existingUser != null)
            {
                if (existingUser.IsDeleted)
                    throw new Exception("This email already exists for an inactive user and should not be used.");
                else
                    throw new Exception("Email already in use.");
            }
            var role = await _roleRepository.GetByCodeAsync(request.RoleCode);
            if (role == null)
                throw new Exception("Role not found.");

            if (role.Code == "ADMIN" && callerRole != "ADMIN")
                throw new Exception("Only admins can create an admin user.");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                RoleId = role.Id,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();
            return new UserResponseDto(user.Id, user.Email, role.Code, role.Name, user.CreatedAt, user.UpdatedAt, user.IsDeleted);
        }
        public async Task<UserResponseDto?> GetUserByIdAsync(Guid id)
        {
            var user = await _userRepository.GetUserWithRolesAsync(id);
            if (user == null) return null;
            return new UserResponseDto(user.Id, user.Email, user.Role?.Code ?? "", user.Role?.Name ?? "", user.CreatedAt, user.UpdatedAt, user.IsDeleted);
        }
        public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllAsync();
            var dtos = new List<UserResponseDto>();
            foreach (var user in users)
            {
                var role = await _roleRepository.GetByIdAsync(user.RoleId);
                dtos.Add(new UserResponseDto(user.Id, user.Email, role?.Code ?? "", role?.Name ?? "", user.CreatedAt, user.UpdatedAt, user.IsDeleted));
            }
            return dtos;
        }
        public async Task<PagedResponseDto<UserResponseDto>> GetPagedAsync(UserPagedRequest request)
        {
            var result = await _userRepository.GetPagedAsync(request);
            var dtos = new List<UserResponseDto>();
            foreach (var user in result.Items)
            {
                var role = user.Role ?? await _roleRepository.GetByIdAsync(user.RoleId);
                var dto = new UserResponseDto(user.Id, user.Email, role?.Code ?? "", role?.Name ?? "", user.CreatedAt, user.UpdatedAt, user.IsDeleted);
                dtos.Add(dto);
            }
            return new PagedResponseDto<UserResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = dtos
            };
        }
        public async Task<UserResponseDto> UpdateUserAsync(Guid id, UpdateUserRequestDto request, string callerRole, Guid callerId)
        {
            var user = await _userRepository.GetUserWithRolesAsync(id);
            if (user == null)
                throw new Exception("User not found.");

            if (user.Role?.Code == "ADMIN" && callerRole != "ADMIN")
                throw new Exception("Only admins can edit an admin user.");

            // Check if the requested email is already used by a DIFFERENT user
            var existingWithEmail = await _userRepository.GetByEmailAsync(request.Email);
            if (existingWithEmail != null && existingWithEmail.Id != id)
            {
                if (existingWithEmail.IsDeleted)
                    throw new Exception("This email already exists for an inactive user and should not be used.");
                else
                    throw new Exception("Email already in use.");
            }

            var role = await _roleRepository.GetByCodeAsync(request.RoleCode);
            if (role == null)
                throw new Exception("Role not found.");

            if (role.Code == "ADMIN" && callerRole != "ADMIN")
                throw new Exception("Only admins can grant admin privileges.");

            if (id == callerId && user.Role?.Code != request.RoleCode)
                throw new Exception("You cannot change your own role.");

            bool roleChanged = user.RoleId != role.Id;

            user.Email = request.Email;
            user.RoleId = role.Id;
            user.Role = role;
            bool passwordChanged = false;
            if (!string.IsNullOrEmpty(request.Password))
            {
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
                passwordChanged = true;
            }
            user.UpdatedAt = DateTime.UtcNow;
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            if (roleChanged || passwordChanged)
            {
                await _revocationChannel.AddRevocationEventAsync(new TokenRevocationMessage { UserId = user.Id });
            }

            return new UserResponseDto(user.Id, user.Email, role.Code, role.Name, user.CreatedAt, user.UpdatedAt, user.IsDeleted);
        }
        public async Task DeleteUserAsync(Guid id, Guid currentUserId, string callerRole)
        {
            var user = await _userRepository.GetUserWithRolesAsync(id);
            if (user == null)
                throw new Exception("User not found.");

            if (user.Role?.Code == "ADMIN" && callerRole != "ADMIN")
                throw new Exception("Only admins can deactivate an admin user.");

            if (user.Id == currentUserId)
                throw new Exception("You cannot deactivate your own account.");

            if (user.IsDeleted)
                throw new Exception("User is already deactivated.");

            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            await _revocationChannel.AddRevocationEventAsync(new TokenRevocationMessage { UserId = user.Id });
        }
        public async Task ReactivateUserAsync(Guid id, string callerRole)
        {
            var user = await _userRepository.GetByIdIncludingDeletedAsync(id);
            if (user == null)
                throw new Exception("User not found.");

            var role = await _roleRepository.GetByIdAsync(user.RoleId);
            if (role?.Code == "ADMIN" && callerRole != "ADMIN")
                throw new Exception("Only admins can reactivate an admin user.");
            if (!user.IsDeleted)
                throw new Exception("User is already active.");

            user.IsDeleted = false;
            user.DeletedAt = null;
            user.UpdatedAt = DateTime.UtcNow;

            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();
        }

        public async Task ForceLogoutAsync(Guid id)
        {
            var user = await _userRepository.GetByIdIncludingDeletedAsync(id);
            if (user == null)
                throw new Exception("User not found.");

            await _revocationChannel.AddRevocationEventAsync(new TokenRevocationMessage { UserId = user.Id });
        }
        public async Task<UserStatsDto> GetStatsAsync()
        {
            var users = await _userRepository.GetAllIncludingDeletedAsync();
            
            var adminCount = 0;
            var standardCount = 0;
            var inactiveCount = 0;
            foreach (var user in users)
            {
                if (user.IsDeleted)
                {
                    inactiveCount++;
                }
                var role = await _roleRepository.GetByIdAsync(user.RoleId);
                if (role?.Code == "ADMIN")
                {
                    adminCount++;
                }
                else
                {
                    standardCount++;
                }
            }
            return new UserStatsDto
            {
                TotalUsers = users.Count(),
                AdminUsers = adminCount,
                StandardUsers = standardCount,
                InactiveUsers = inactiveCount
            };
        }
    }
}
