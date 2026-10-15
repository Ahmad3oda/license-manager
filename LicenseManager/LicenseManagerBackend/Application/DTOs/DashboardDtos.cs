

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Statistics for clients.</summary>
    public class ClientStatsResponseDto
    {
        public int TotalClients { get; set; }
        public int ActiveClients { get; set; }
        public int InactiveClients { get; set; }
        public int TotalProductsLinked { get; set; }
    }

    /// <summary>Statistics for products.</summary>
    public class ProductStatsResponseDto
    {
        public int TotalProducts { get; set; }
        public int TotalRegisteredClients { get; set; }
        public int ActiveLicenses { get; set; }
        public int RevokedLicenses { get; set; }
    }

    /// <summary>Statistics for license requests.</summary>
    public class LicenseRequestStatsDto
    {
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int RejectedRequests { get; set; }
    }

    /// <summary>Statistics for issued licenses.</summary>
    public class LicenseStatsDto
    {
        public int TotalLicenses { get; set; }
        public int Running { get; set; }
        public int Pending { get; set; }
        public int Revoked { get; set; }
        public int Expired { get; set; }
    }

    /// <summary>Statistics for serial numbers.</summary>
    public class SerialNumberStatsDto
    {
        public int TotalSerials { get; set; }
        public int Active { get; set; }
        public int LinkedToLicenses { get; set; }
        public int LinkedToActiveLicenses { get; set; }
        public int Available { get; set; }
    }

}

