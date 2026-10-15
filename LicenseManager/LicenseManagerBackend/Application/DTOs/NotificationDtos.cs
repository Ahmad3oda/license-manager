using System;

namespace LicenseManagerBackend.Application.DTOs
{
    /// <summary>
    /// Payload broadcast to SignalR clients when a new license request is created.
    /// </summary>
    public class LicenseRequestNotificationDto
    {
        public LicenseRequestResponseDto Request { get; set; } = null!;
        public int PendingCount { get; set; }
        public LicenseRequestStatsDto Stats { get; set; } = null!;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Payload broadcast to SignalR clients when a license request status changes (approve/reject).
    /// </summary>
    public class LicenseRequestStatusChangedDto
    {
        public long RequestId { get; set; }
        public string NewStatus { get; set; } = string.Empty;
        public int PendingCount { get; set; }
        public LicenseRequestStatsDto Stats { get; set; } = null!;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
