using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface INotificationService
    {
        Task NotifyLicenseRequestCreatedAsync(LicenseRequestNotificationDto payload, string? excludeConnectionId = null);
        Task NotifyLicenseRequestStatusChangedAsync(LicenseRequestStatusChangedDto payload);
    }
}
