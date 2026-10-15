using System.Collections.Generic;

namespace LicenseManagerBackend.Domain.Entities
{
    public class Client
    {
        public long ClientId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string ClientCode { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public ICollection<ClientSerialNumber> ClientSerialNumbers { get; set; } = new List<ClientSerialNumber>();
        public ICollection<LicenseRequest> LicenseRequests { get; set; } = new List<LicenseRequest>();
        public ICollection<IssuedLicense> IssuedLicenses { get; set; } = new List<IssuedLicense>();
        public ICollection<ClientEvent> ClientEvents { get; set; } = new List<ClientEvent>();
        
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAtUtc { get; set; }
        public string? DeletedByUserId { get; set; }
    }
}
