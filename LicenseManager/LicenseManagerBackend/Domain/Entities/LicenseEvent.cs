using System;

namespace LicenseManagerBackend.Domain.Entities
{
    public class LicenseEvent
    {
        public long EventId { get; set; }
        
        public long IssuedLicenseId { get; set; }
        public IssuedLicense IssuedLicense { get; set; } = null!;
        
        public DateTime EventDate { get; set; } = DateTime.UtcNow;
        public string EventType { get; set; } = string.Empty;
        
        public string OldStatus { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        
        public string Actor { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }
}
