namespace LicenseManagerBackend.Domain.Entities
{
    public class LicenseRequest
    {
        public long LicenseRequestId { get; set; }
        public string RequestCode { get; set; } = string.Empty;

        public long ClientId { get; set; }
        public Client Client { get; set; } = null!;

        public long SerialNumberId { get; set; }
        public ClientSerialNumber SerialNumber { get; set; } = null!;

        public string RequestSource { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty;
        public string MachineFingerprintHash { get; set; } = string.Empty;
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public string RequestStatus { get; set; } = "In Progress";
        
        public IssuedLicense IssuedLicense { get; set; } = null!;
    }
}
