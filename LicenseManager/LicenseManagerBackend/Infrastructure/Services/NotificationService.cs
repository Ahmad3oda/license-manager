using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace LicenseManagerBackend.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IHubContext<LicenseManagerHub> _hubContext;
        private const string LicenseRequestViewersGroup = "LicenseRequestViewers";

        public NotificationService(IHubContext<LicenseManagerHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyLicenseRequestCreatedAsync(LicenseRequestNotificationDto payload, string? excludeConnectionId = null)
        {
            var clients = _hubContext.Clients.Group(LicenseRequestViewersGroup);
            if (!string.IsNullOrEmpty(excludeConnectionId))
            {
                clients = _hubContext.Clients.GroupExcept(LicenseRequestViewersGroup, excludeConnectionId);
            }
            await clients.SendAsync("LicenseRequestCreated", payload);
        }

        public async Task NotifyLicenseRequestStatusChangedAsync(LicenseRequestStatusChangedDto payload)
        {
            await _hubContext.Clients
                .Group(LicenseRequestViewersGroup)
                .SendAsync("LicenseRequestStatusChanged", payload);
        }
    }
}
