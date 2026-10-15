using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<ProductResponseDto>> GetAllAsync();
        Task<ProductResponseDto?> GetByIdAsync(long id);
        Task<PagedResponseDto<ProductResponseDto>> GetPagedAsync(ProductPagedRequest request);
        Task<ProductResponseDto> CreateAsync(CreateProductRequestDto dto);
        Task UpdateAsync(long id, UpdateProductRequestDto dto);
        Task DeleteAsync(long id);

        Task<ProductStatsResponseDto> GetStatsAsync();
    }
}


