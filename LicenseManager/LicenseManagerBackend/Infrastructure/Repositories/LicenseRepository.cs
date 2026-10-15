using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Collections.Generic;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class LicenseRepository : GenericRepository<IssuedLicense>, ILicenseRepository
    {
        public LicenseRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<(IEnumerable<IssuedLicense> Items, int TotalCount)> GetPagedAsync(LicensePagedRequest request)
        {
            var query = _dbSet.Include(x => x.Client).Include(x => x.SerialNumber).Include(x => x.LicenseRequest).Include(x => x.Contract).AsQueryable();

            query = query.Where(x => !x.Client!.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.ActivationKey.ToLower().Contains(search) || 
                                         (x.SerialNumber != null && x.SerialNumber.SerialNumber.ToLower().Contains(search)));
            }
            
            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                query = query.Where(x => x.Status == request.Status);
            }

            if (request.ClientId.HasValue)
            {
                query = query.Where(x => x.ClientId == request.ClientId.Value);
            }

            if (request.ProductId.HasValue)
            {
                query = query.Where(x => x.SerialNumber != null && x.SerialNumber.ProductId == request.ProductId.Value);
            }

            if (request.SortBy == "serialNumber")
                query = request.SortDescending ? query.OrderByDescending(x => x.SerialNumber!.SerialNumber) : query.OrderBy(x => x.SerialNumber!.SerialNumber);
            else if (request.SortBy == "activationKey")
                query = request.SortDescending ? query.OrderByDescending(x => x.ActivationKey) : query.OrderBy(x => x.ActivationKey);
            else if (request.SortBy == "status")
                query = request.SortDescending ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status);
            else if (request.SortBy == "clientName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Client!.ClientName) : query.OrderBy(x => x.Client!.ClientName);
            else if (request.SortBy == "productName")
                query = request.SortDescending ? query.OrderByDescending(x => x.SerialNumber!.Product!.ProductName) : query.OrderBy(x => x.SerialNumber!.Product!.ProductName);
            else if (request.SortBy == "clientCode")
                query = request.SortDescending ? query.OrderByDescending(x => x.Client!.ClientCode) : query.OrderBy(x => x.Client!.ClientCode);
            else if (request.SortBy == "expiryDate")
                query = request.SortDescending ? query.OrderByDescending(x => x.ExpiryDate) : query.OrderBy(x => x.ExpiryDate);
            else if (request.SortBy == "changedAt")
                query = request.SortDescending ? query.OrderByDescending(x => x.ChangedAtUtc) : query.OrderBy(x => x.ChangedAtUtc);
            else
                query = query.OrderByDescending(x => x.IssuedLicenseId);

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<IssuedLicense?> GetByActivationKeyAsync(string activationKey)
        {
            return await _dbSet
                .Include(x => x.Client)
                .Include(x => x.SerialNumber)
                .Include(x => x.LicenseRequest)
                .Include(x => x.Contract)
                .FirstOrDefaultAsync(x => x.ActivationKey == activationKey);
        }

        public async Task<IssuedLicense?> GetByIdWithDetailsAsync(long id)
        {
            return await _dbSet
                .Include(x => x.Client)
                .Include(x => x.SerialNumber)
                .Include(x => x.LicenseRequest)
                .Include(x => x.Contract)
                .FirstOrDefaultAsync(x => x.IssuedLicenseId == id);
        }
    }
}

