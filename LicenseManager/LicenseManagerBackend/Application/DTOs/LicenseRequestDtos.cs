using System.ComponentModel.DataAnnotations;

namespace LicenseManagerBackend.Application.DTOs
{

    public class ApproveLicenseRequestDto
    {
        /// <example>1</example>
        public long TemplateId { get; set; }

        /// <example>{"Users": "10"}</example>
        public string ContractData { get; set; } = "{}";

        /// <example>2027-01-01T00:00:00Z</example>
        public DateTime? ExpiryDate { get; set; }
    }


    /// <summary>Details of a license request.</summary>
    public class LicenseRequestResponseDto
    {
        public long LicenseRequestId { get; set; }
        public string RequestCode { get; set; } = string.Empty;
        public long ClientId { get; set; }
        public long SerialNumberId { get; set; }
        public string RequestSource { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty;
        public string MachineFingerprintHash { get; set; } = string.Empty;
        public string? RequestStatus { get; set; }
        public string? ClientName { get; set; }
        public string? SerialNumber { get; set; }
        public long ProductId { get; set; }
        public string? ProductName { get; set; }
    }


    /// <summary>Data for registering a new license request from a client.</summary>
    public class RegisterLicenseRequestDto
    {
        /// <example>Acme Corp</example>
        [Required(ErrorMessage = "Client Name is required.")]
        [StringLength(255, ErrorMessage = "Client Name cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Client Name cannot be empty or whitespace.")]
        public string ClientName { get; set; } = string.Empty;
        
        /// <example>contact@acme.com</example>
        [Required(ErrorMessage = "Client Email is required.")]
        [StringLength(255, ErrorMessage = "Client Email cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Client Email cannot be empty or whitespace.")]
        public string ClientEmail { get; set; } = string.Empty;
        
        /// <example>Enterprise CRM</example>
        [Required(ErrorMessage = "Product Name is required.")]
        [StringLength(255, ErrorMessage = "Product Name cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Product Name cannot be empty or whitespace.")]
        public string ProductName { get; set; } = string.Empty;
        
        /// <example>W1JFUVVFU1RdDQpDbGllbnRDb2RlPUFDMEUwMDE=</example>
        [Required(ErrorMessage = "Request File Base64 is required.")]
        [StringLength(2000000, ErrorMessage = "Request File is too large (maximum 1.5MB).")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Request File Base64 cannot be empty or whitespace.")]
        public string ReqFileBase64 { get; set; } = string.Empty;
        
        /// <example>API</example>
        public string RequestSource { get; set; } = "API";
    }

    /// <summary>Response details after registering a license request.</summary>
    public class RegisterLicenseResponseDto
    {
        public string RequestStatus { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty;
        public string RequestCode { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>Details of an existing contract for a renewal request.</summary>
    public class RenewalContextDto
    {
        public long? TemplateId { get; set; }
        public string? ContractData { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }


}

