using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IClientSerialNumberService
    {
        Task<IEnumerable<ClientSerialNumberResponseDto>> GetAllAsync();
        Task<ClientSerialNumberResponseDto?> GetByIdAsync(long id);
        Task<PagedResponseDto<ClientSerialNumberResponseDto>> GetPagedAsync(SerialNumberPagedRequest request);

        Task<IEnumerable<SerialNumberEventDto>> GetEventsAsync(long id);
        Task<SerialNumberStatsDto> GetStatsAsync();
    }
}


