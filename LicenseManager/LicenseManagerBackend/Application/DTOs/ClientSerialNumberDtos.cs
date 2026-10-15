

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details of a client serial number.</summary>
    public class ClientSerialNumberResponseDto
    {
        public long SerialNumberId { get; set; }
        public long ClientId { get; set; }
        public long ProductId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string SerialStatus { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public string? ProductName { get; set; }
        public string MachineFingerprintHash { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
    }


}

