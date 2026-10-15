using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IContractTemplateService
    {
        Task<IEnumerable<ContractTemplateResponseDto>> GetAllAsync(long? productId = null);
        Task<PagedResponseDto<ContractTemplateResponseDto>> GetPagedAsync(ContractTemplatePagedRequest request);
        Task<ContractTemplateResponseDto?> GetByIdAsync(long id);
        Task<ContractTemplateResponseDto> CreateAsync(CreateContractTemplateRequestDto dto);
        Task<ContractTemplateResponseDto> UpdateAsync(long id, UpdateContractTemplateRequestDto dto);
        Task DeleteAsync(long id);
    }
}


