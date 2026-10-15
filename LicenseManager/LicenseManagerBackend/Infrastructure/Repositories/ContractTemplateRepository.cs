using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Repositories
{
    public class ContractTemplateRepository : GenericRepository<ContractTemplate>, IContractTemplateRepository
    {
        public ContractTemplateRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<(IEnumerable<ContractTemplate> Items, int TotalCount)> GetPagedAsync(ContractTemplatePagedRequest request)
        {
            var query = _dbSet.Include(x => x.Product).AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.ToLower();
                query = query.Where(x => x.TemplateName.ToLower().Contains(search));
            }

            if (request.ProductId.HasValue)
                query = query.Where(x => x.ProductId == request.ProductId.Value);

            if (request.SortBy == "templateName")
                query = request.SortDescending ? query.OrderByDescending(x => x.TemplateName) : query.OrderBy(x => x.TemplateName);
            else if (request.SortBy == "productName")
                query = request.SortDescending ? query.OrderByDescending(x => x.Product!.ProductName) : query.OrderBy(x => x.Product!.ProductName);
            else if (request.SortBy == "createdAt")
                query = request.SortDescending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt);
            else
                query = query.OrderByDescending(x => x.Id);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync();

            return (items, totalCount);
        }
    }
}

