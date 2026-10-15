namespace LicenseManagerBackend.Domain.Entities
{
    public class IssuedLicense
    {
        public long IssuedLicenseId { get; set; }
        
        public long ClientId { get; set; }
        public Client Client { get; set; } = null!;

        public long SerialNumberId { get; set; }
        public ClientSerialNumber SerialNumber { get; set; } = null!;

        public long LicenseRequestId { get; set; }
        public LicenseRequest LicenseRequest { get; set; } = null!;

        public string ActivationKey { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string IssuedLicenseHash { get; set; } = string.Empty;
        public System.DateTime? ExpiryDate { get; set; }
        public System.DateTime? ChangedAtUtc { get; set; }

        public long? ContractId { get; set; }
        public Contract? Contract { get; set; }
    }
}
