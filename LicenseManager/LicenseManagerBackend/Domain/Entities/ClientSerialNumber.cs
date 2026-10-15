using System.Collections.Generic;

namespace LicenseManagerBackend.Domain.Entities
{
    public class ClientSerialNumber
    {
        public long SerialNumberId { get; set; }
        
        public long ClientId { get; set; }
        public Client Client { get; set; } = null!;

        public long ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public string SerialNumber { get; set; } = string.Empty;
        public string SerialStatus { get; set; } = string.Empty;
        public string MachineFingerprintHash { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }

        public ICollection<LicenseRequest> LicenseRequests { get; set; } = new List<LicenseRequest>();
        public ICollection<IssuedLicense> IssuedLicenses { get; set; } = new List<IssuedLicense>();
    }
}
