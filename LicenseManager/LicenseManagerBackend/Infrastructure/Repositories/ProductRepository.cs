using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(AppDbContext context) : base(context)
        {
        }

        public new async Task<IEnumerable<Product>> GetAllAsync()
        {
            return await _dbSet.Include(p => p.ClientSerialNumbers)
                               .ThenInclude(cs => cs.Client)
                               .ThenInclude(c => c.IssuedLicenses)
                               .ToListAsync();
        }

        public async Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedAsync(ProductPagedRequest request)
        {
            var query = _dbSet.Include(p => p.ClientSerialNumbers)
                              .ThenInclude(cs => cs.Client)
                              .ThenInclude(c => c.IssuedLicenses)
                              .Include(p => p.ClientSerialNumbers)
                              .ThenInclude(cs => cs.Client)
                              .ThenInclude(c => c.ClientSerialNumbers)
                              .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.ProductName.ToLower().Contains(search) || 
                                         x.ProductCode.ToLower().Contains(search));
            }

            if (request.SortBy == "productName")
                query = request.SortDescending ? query.OrderByDescending(x => x.ProductName) : query.OrderBy(x => x.ProductName);
            else if (request.SortBy == "productCode")
                query = request.SortDescending ? query.OrderByDescending(x => x.ProductCode) : query.OrderBy(x => x.ProductCode);
            else
                query = query.OrderByDescending(x => x.ProductId);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }

        public async Task<bool> HasAnyLinkedRecordsAsync(long productId)
        {
            var hasSerialNumbers = await _context.Set<ClientSerialNumber>().AnyAsync(x => x.ProductId == productId);
            if (hasSerialNumbers) return true;

            var hasContracts = await _context.Set<Contract>().AnyAsync(x => x.ProductId == productId);
            if (hasContracts) return true;

            var hasContractTemplates = await _context.Set<ContractTemplate>().AnyAsync(x => x.ProductId == productId);
            if (hasContractTemplates) return true;

            return false;
        }
    }
}

