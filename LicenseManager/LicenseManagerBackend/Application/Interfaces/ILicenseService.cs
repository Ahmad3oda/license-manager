using System.Threading.Tasks;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicenseService
    {
        Task<PagedResponseDto<IssuedLicenseResponseDto>> GetPagedLicensesAsync(LicensePagedRequest request);
        Task<LicensePayloadDto> BindLicenseAsync(string activationKey, string machineFingerprint);
        Task<IEnumerable<LicenseEventDto>> GetEventsAsync(long id);
        Task ChangeStatusAsync(long id, string newStatus, string? reason = null);
        Task<LicenseStatsDto> GetStatsAsync();
        Task<ContractResponseDto> GetContractAsync(long issuedLicenseId);
        Task UpdateContractAsync(long issuedLicenseId, UpdateContractRequestDto dto);
        Task<(byte[] FileContents, string FileName)> DownloadLicenseAsync(long id);
    }
}


