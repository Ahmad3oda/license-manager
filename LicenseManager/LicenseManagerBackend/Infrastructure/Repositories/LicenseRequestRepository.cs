using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class LicenseRequestRepository : GenericRepository<LicenseRequest>, ILicenseRequestRepository
    {
        public LicenseRequestRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<int> GetPendingCountAsync()
        {
            return await _dbSet.CountAsync(x => x.RequestStatus == "Pending");
        }

        public async Task<(IEnumerable<LicenseRequest> Items, int TotalCount)> GetPagedAsync(LicenseRequestPagedRequest request)
        {
            var query = _dbSet.Include(x => x.Client).Include(x => x.SerialNumber).ThenInclude(sn => sn.Product).AsQueryable();

            query = query.Where(x => !x.Client!.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.RequestCode.ToLower().Contains(search) || 
                                         x.Client!.ClientName.ToLower().Contains(search) ||
                                         (x.SerialNumber != null && x.SerialNumber.SerialNumber.ToLower().Contains(search)));
            }

            if (request.ClientId.HasValue)
                query = query.Where(x => x.ClientId == request.ClientId.Value);

            if (request.ProductId.HasValue)
                query = query.Where(x => x.SerialNumber.ProductId == request.ProductId.Value);

            if (!string.IsNullOrWhiteSpace(request.Source))
                query = query.Where(x => x.RequestSource == request.Source);
            if (!string.IsNullOrWhiteSpace(request.Status))
                query = query.Where(x => x.RequestStatus == request.Status);
            if (!string.IsNullOrWhiteSpace(request.Type))
                query = query.Where(x => x.RequestType == request.Type);

            if (request.SortBy == "requestCode")
                query = request.SortDescending ? query.OrderByDescending(x => x.RequestCode) : query.OrderBy(x => x.RequestCode);
            else if (request.SortBy == "clientName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Client!.ClientName) : query.OrderBy(x => x.Client!.ClientName);
            else if (request.SortBy == "productName")
                query = request.SortDescending ? query.OrderByDescending(x => x.SerialNumber!.Product!.ProductName) : query.OrderBy(x => x.SerialNumber!.Product!.ProductName);
            else
                query = query.OrderByDescending(x => x.LicenseRequestId);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }
    }
}

