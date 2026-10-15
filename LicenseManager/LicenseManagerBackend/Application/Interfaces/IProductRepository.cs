using System.Threading.Tasks;
using System.Collections.Generic;
using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IProductRepository : IGenericRepository<Product>
    {
        new Task<IEnumerable<Product>> GetAllAsync();
        Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedAsync(ProductPagedRequest request);
        Task<bool> HasAnyLinkedRecordsAsync(long productId);
    }
}

