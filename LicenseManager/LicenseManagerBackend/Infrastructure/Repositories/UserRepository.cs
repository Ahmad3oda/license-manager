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
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _dbSet.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<IEnumerable<User>> GetAllIncludingDeletedAsync()
        {
            return await _dbSet.IgnoreQueryFilters().ToListAsync();
        }

        public async Task<User?> GetByIdIncludingDeletedAsync(Guid id)
        {
            return await _dbSet.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<User?> GetUserWithRolesAsync(Guid id)
        {
            return await _dbSet.Include(u => u.Role)
                               .ThenInclude(r => r.RolePermissions)
                               .ThenInclude(rp => rp.Permission)
                               .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<User?> GetByEmailWithRolesAsync(string email)
        {
            return await _dbSet.Include(u => u.Role)
                               .ThenInclude(r => r.RolePermissions)
                               .ThenInclude(rp => rp.Permission)
                               .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<(IEnumerable<User> Items, int TotalCount)> GetPagedAsync(UserPagedRequest request)
        {
            var query = _dbSet.Include(u => u.Role).AsQueryable();
            var currentId = request.CurrentUserId;

            if (!request.IncludeDeleted)
            {
                // Default: hide deleted/deactivated users
                query = query.Where(u => !u.IsDeleted);
            }
            else
            {
                // Include deleted users requires ignoring the EF global query filter
                query = query.IgnoreQueryFilters();

                if (!string.IsNullOrWhiteSpace(request.ActivationStatus)
                         && !request.ActivationStatus.Equals("All", StringComparison.OrdinalIgnoreCase))
                {
                    // IncludeDeleted=true and a specific status filter is selected
                    if (request.ActivationStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(u => !u.IsDeleted);
                    }
                    else if (request.ActivationStatus.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(u => u.IsDeleted);
                    }
                }
            }
            // else: IncludeDeleted=true with "All" status → return every user, no extra filter

            if (!string.IsNullOrWhiteSpace(request.Role) && !request.Role.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                var roleSearch = request.Role.ToLower();
                query = query.Where(u => u.Role != null && u.Role.Code.ToLower() == roleSearch);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.Email.ToLower().Contains(search) || 
                                         (x.Role != null && x.Role.Name.ToLower().Contains(search)));
            }

            if (request.CurrentUserId.HasValue)
            {
                var pinnedId = request.CurrentUserId.Value;
                // Pin the current user's row to the top, then apply the chosen sort
                var orderedQuery = query.OrderByDescending(x => x.Id == pinnedId ? 1 : 0);

                if (request.SortBy == "email")
                    query = request.SortDescending ? orderedQuery.ThenByDescending(x => x.Email) : orderedQuery.ThenBy(x => x.Email);
                else if (request.SortBy == "role")
                    query = request.SortDescending ? orderedQuery.ThenByDescending(x => x.Role!.Name) : orderedQuery.ThenBy(x => x.Role!.Name);
                else if (request.SortBy == "createdAt")
                    query = request.SortDescending ? orderedQuery.ThenByDescending(x => x.CreatedAt) : orderedQuery.ThenBy(x => x.CreatedAt);
                else if (request.SortBy == "status")
                    query = request.SortDescending ? orderedQuery.ThenByDescending(x => x.IsDeleted) : orderedQuery.ThenBy(x => x.IsDeleted);
                else
                    query = orderedQuery.ThenByDescending(x => x.Id);
            }
            else
            {
                if (request.SortBy == "email")
                    query = request.SortDescending ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email);
                else if (request.SortBy == "role")
                    query = request.SortDescending ? query.OrderByDescending(x => x.Role!.Name) : query.OrderBy(x => x.Role!.Name);
                else if (request.SortBy == "createdAt")
                    query = request.SortDescending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt);
                else if (request.SortBy == "status")
                    query = request.SortDescending ? query.OrderByDescending(x => x.IsDeleted) : query.OrderBy(x => x.IsDeleted);
                else
                    query = query.OrderByDescending(x => x.Id);
            }

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }
    }
}

