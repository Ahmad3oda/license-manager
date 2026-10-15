using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class PermissionRepository : GenericRepository<Permission>, IPermissionRepository
    {
        public PermissionRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<(IEnumerable<Permission> Items, int TotalCount)> GetPagedAsync(PermissionPagedRequest request)
        {
            var query = _dbSet.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.Name.ToLower().Contains(search));
            }

            if (request.SortBy == "permissionName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
            else
                query = query.OrderByDescending(x => x.Id);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }
    }
}

