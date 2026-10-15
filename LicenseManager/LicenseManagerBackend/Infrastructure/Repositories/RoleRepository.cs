using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class RoleRepository : GenericRepository<Role>, IRoleRepository
    {
        public RoleRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<Role?> GetByNameAsync(string name)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.Name == name);
        }

        public async Task<Role?> GetByCodeAsync(string code)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.Code.ToUpper() == code.ToUpper());
        }

        public async Task<bool> ExistsByCodeAsync(string code)
        {
            return await _dbSet.AnyAsync(r => r.Code.ToUpper() == code.ToUpper());
        }

        public async Task<Role?> GetRoleWithPermissionsAsync(Guid id)
        {
            return await _dbSet.Include(r => r.RolePermissions)
                               .ThenInclude(rp => rp.Permission)
                               .Include(r => r.Users)
                               .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<Role?> GetRoleWithPermissionsByCodeAsync(string code)
        {
            return await _dbSet.Include(r => r.RolePermissions)
                               .ThenInclude(rp => rp.Permission)
                               .Include(r => r.Users)
                               .FirstOrDefaultAsync(r => r.Code.ToUpper() == code.ToUpper());
        }

        public async Task<(IEnumerable<Role> Items, int TotalCount)> GetPagedAsync(RolePagedRequest request)
        {
            var query = _dbSet.Include(r => r.Users).AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.Name.ToLower().Contains(search) || 
                                         x.Code.ToLower().Contains(search));
            }

            if (request.SortBy == "roleName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
            else if (request.SortBy == "roleCode")
                query = request.SortDescending ? query.OrderByDescending(x => x.Code) : query.OrderBy(x => x.Code);
            else
                query = query.OrderByDescending(x => x.Id);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }
    }
}

