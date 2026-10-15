using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IClientService
    {
        Task<IEnumerable<ClientResponseDto>> GetAllAsync();
        Task<ClientResponseDto?> GetByIdAsync(long id);
        Task<PagedResponseDto<ClientResponseDto>> GetPagedAsync(ClientPagedRequest request);
        Task<ClientResponseDto> CreateAsync(CreateClientRequestDto dto);
        Task UpdateAsync(long id, UpdateClientRequestDto dto);
        Task DeleteAsync(long id);
        Task ReactivateAsync(long id);

        Task<ClientStatsResponseDto> GetStatsAsync();
    }
}


