using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details of an issued license.</summary>
    public class IssuedLicenseResponseDto
    {
        public long IssuedLicenseId { get; set; }
        public long ClientId { get; set; }
        public long SerialNumberId { get; set; }
        public long LicenseRequestId { get; set; }
        public string ActivationKey { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string IssuedLicenseHash { get; set; } = string.Empty;
        public DateTime? ExpiryDate { get; set; }
        public DateTime? ChangedAt { get; set; }

        // Flattened properties for the frontend
        public ClientResponseDto? Client { get; set; }
        public ClientSerialNumberResponseDto? SerialNumber { get; set; }
        public LicenseRequestResponseDto? LicenseRequest { get; set; }
    }


    public class LicensePayloadDto
    {
        public string LicenseData { get; set; } = string.Empty;
    }

}

