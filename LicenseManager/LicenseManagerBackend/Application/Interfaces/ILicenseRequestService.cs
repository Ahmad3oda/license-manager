using System.Collections.Generic;
using System.Threading.Tasks;


namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicenseRequestService
    {
        Task<IEnumerable<LicenseRequestResponseDto>> GetAllAsync();
        Task<LicenseRequestResponseDto?> GetByIdAsync(long id);
        Task<PagedResponseDto<LicenseRequestResponseDto>> GetPagedAsync(LicenseRequestPagedRequest request);
        Task<RenewalContextDto?> GetRenewalContextAsync(long requestId);
        Task<RegisterLicenseResponseDto> RegisterAsync(RegisterLicenseRequestDto dto, string? excludeConnectionId = null);

        Task ApproveAsync(long requestId, ApproveLicenseRequestDto dto);
        Task RejectAsync(long requestId, string reason);
        Task<LicenseRequestStatsDto> GetStatsAsync();
        Task<int> GetPendingCountAsync();
        Task<IEnumerable<LicenseRequestEventDto>> GetEventsAsync(long id);
    }
}


