using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Services
{
    public class PermissionAuthorizationService : IPermissionAuthorizationService
    {
        private readonly AppDbContext _context;

        public PermissionAuthorizationService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> HasPermissionAsync(Guid userId, string permissionName)
        {
            var hasPermission = await _context.Users
                .Where(u => u.Id == userId && !u.IsDeleted)
                .SelectMany(u => u.Role.RolePermissions)
                .AnyAsync(rp => rp.Permission.Name == permissionName);

            return hasPermission;
        }
    }
}
