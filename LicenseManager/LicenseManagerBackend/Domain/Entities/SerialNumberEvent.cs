using System;

namespace LicenseManagerBackend.Domain.Entities
{
    public class SerialNumberEvent
    {
        public long EventId { get; set; }
        
        public long SerialNumberId { get; set; }
        public ClientSerialNumber SerialNumber { get; set; } = null!;
        
        public DateTime EventDate { get; set; } = DateTime.UtcNow;
        public string EventType { get; set; } = string.Empty;
        
        public string Actor { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }
}
