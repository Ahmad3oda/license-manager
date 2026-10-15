using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class ClientRepository : GenericRepository<Client>, IClientRepository
    {
        public ClientRepository(AppDbContext context) : base(context)
        {
        }

        public new async Task<IEnumerable<Client>> GetAllAsync()
        {
            return await _dbSet.Include(c => c.IssuedLicenses)
                               .Include(c => c.ClientSerialNumbers)
                                   .ThenInclude(s => s.Product)
                               .Include(c => c.ClientSerialNumbers)
                                   .ThenInclude(s => s.IssuedLicenses)
                               .ToListAsync();
        }

        public async Task<(IEnumerable<Client> Items, int TotalCount)> GetPagedAsync(ClientPagedRequest request)
        {
            var query = _dbSet.Include(c => c.IssuedLicenses)
                              .Include(c => c.ClientSerialNumbers)
                                  .ThenInclude(s => s.Product)
                              .Include(c => c.ClientSerialNumbers)
                                  .ThenInclude(s => s.IssuedLicenses)
                              .AsQueryable();

            if (request.IncludeDeleted)
            {
                query = query.IgnoreQueryFilters();

                if (!string.IsNullOrWhiteSpace(request.ActivationStatus) && request.ActivationStatus != "All")
                {
                    if (request.ActivationStatus == "Active")
                        query = query.Where(x => !x.IsDeleted);
                    else if (request.ActivationStatus == "Inactive")
                        query = query.Where(x => x.IsDeleted);
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.ClientName.ToLower().Contains(search) || 
                                         x.ClientCode.ToLower().Contains(search) ||
                                         x.Email.ToLower().Contains(search));
            }

            if (request.SortBy == "clientName")
                query = request.SortDescending ? query.OrderByDescending(x => x.ClientName) : query.OrderBy(x => x.ClientName);
            else if (request.SortBy == "clientCode")
                query = request.SortDescending ? query.OrderByDescending(x => x.ClientCode) : query.OrderBy(x => x.ClientCode);
            else if (request.SortBy == "email")
                query = request.SortDescending ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email);
            else if (request.SortBy == "status")
                query = request.SortDescending 
                    ? query.OrderByDescending(x => x.IssuedLicenses.Any(l => l.Status == "Running") ? 1 : (x.IssuedLicenses.Any(l => l.Status == "Pending") ? 2 : 3)) 
                    : query.OrderBy(x => x.IssuedLicenses.Any(l => l.Status == "Running") ? 1 : (x.IssuedLicenses.Any(l => l.Status == "Pending") ? 2 : 3));
            else if (request.SortBy == "numberOfProducts")
                query = request.SortDescending 
                    ? query.OrderByDescending(x => x.ClientSerialNumbers.Count)
                    : query.OrderBy(x => x.ClientSerialNumbers.Count);
            else
                query = query.OrderByDescending(x => x.ClientId);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }

        public async Task<Client?> GetByEmailIncludingDeletedAsync(string email)
        {
            return await _dbSet.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Email == email);
        }

        public async Task<Client?> GetByIdIncludingDeletedAsync(long id)
        {
            return await _dbSet.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == id);
        }
    }
}

