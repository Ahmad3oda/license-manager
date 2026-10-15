using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class ClientSerialNumberRepository : GenericRepository<ClientSerialNumber>, IClientSerialNumberRepository
    {
        public ClientSerialNumberRepository(AppDbContext context) : base(context)
        {
        }

        public new async Task<IEnumerable<ClientSerialNumber>> GetAllAsync()
        {
            return await _dbSet.Include(s => s.IssuedLicenses).ToListAsync();
        }

        public async Task<(IEnumerable<ClientSerialNumber> Items, int TotalCount)> GetPagedAsync(SerialNumberPagedRequest request)
        {
            var query = _dbSet.Include(x => x.Client).Include(x => x.Product).Include(x => x.IssuedLicenses).AsQueryable();

            query = query.Where(x => !x.Client!.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.SerialNumber.ToLower().Contains(search) || 
                                         x.Client!.ClientName.ToLower().Contains(search));
            }

            if (request.ClientId.HasValue)
            {
                query = query.Where(x => x.ClientId == request.ClientId.Value);
            }

            if (request.ProductId.HasValue)
            {
                query = query.Where(x => x.ProductId == request.ProductId.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                if (request.Status == "Active")
                {
                    query = query.Where(x => x.IssuedLicenses.Any(l => l.Status == "Running"));
                }
                else if (request.Status == "Pending")
                {
                    query = query.Where(x => !x.IssuedLicenses.Any(l => l.Status == "Running") && x.IssuedLicenses.Any(l => l.Status == "Pending"));
                }
                else if (request.Status == "Inactive")
                {
                    query = query.Where(x => !x.IssuedLicenses.Any(l => l.Status == "Running") && !x.IssuedLicenses.Any(l => l.Status == "Pending"));
                }
            }

            if (request.SortBy == "serialNumber")
                query = request.SortDescending ? query.OrderByDescending(x => x.SerialNumber) : query.OrderBy(x => x.SerialNumber);
            else if (request.SortBy == "clientName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Client!.ClientName) : query.OrderBy(x => x.Client!.ClientName);
            else if (request.SortBy == "productName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Product!.ProductName) : query.OrderBy(x => x.Product!.ProductName);
            else if (request.SortBy == "serialStatus")
                query = request.SortDescending 
                    ? query.OrderByDescending(x => x.IssuedLicenses.Any(l => l.Status == "Running") ? 1 : (x.IssuedLicenses.Any(l => l.Status == "Pending") ? 2 : 3)) 
                    : query.OrderBy(x => x.IssuedLicenses.Any(l => l.Status == "Running") ? 1 : (x.IssuedLicenses.Any(l => l.Status == "Pending") ? 2 : 3));
            else if (request.SortBy == "createdAtUtc")
                query = request.SortDescending ? query.OrderByDescending(x => x.CreatedAtUtc) : query.OrderBy(x => x.CreatedAtUtc);
            else
                query = query.OrderByDescending(x => x.CreatedAtUtc);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }
        
        public async Task<IEnumerable<ClientSerialNumber>> GetAllWithLicensesAsync()
        {
            return await _dbSet.Include(x => x.IssuedLicenses).ToListAsync();
        }
    }
}

