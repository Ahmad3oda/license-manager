using System.ComponentModel.DataAnnotations;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details of a client.</summary>
    public class ClientResponseDto
    {
        public long ClientId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string ClientCode { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<ClientProductLinkDto> LinkedProducts { get; set; } = new List<ClientProductLinkDto>();
        public string LicenseStatus { get; set; } = string.Empty;
        public string PrimarySerialNumber { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    /// <summary>Details of a product linked to a client.</summary>
    public class ClientProductLinkDto
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string LicenseStatus { get; set; } = string.Empty;
    }

    /// <summary>Data for creating a new client.</summary>
    public class CreateClientRequestDto
    {
        /// <example>Acme Corp</example>
        [Required(ErrorMessage = "Client Name is required.")]
        [StringLength(255, ErrorMessage = "Client Name cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Client Name cannot be empty or whitespace.")]
        public string ClientName { get; set; } = string.Empty;
        
        /// <example>contact@acme.com</example>
        [Required(ErrorMessage = "Email is required.")]
        [StringLength(255, ErrorMessage = "Email cannot exceed 255 characters.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>Data for updating a client.</summary>
    public class UpdateClientRequestDto
    {
        /// <example>Acme Corp</example>
        [Required(ErrorMessage = "Client Name is required.")]
        [StringLength(255, ErrorMessage = "Client Name cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Client Name cannot be empty or whitespace.")]
        public string ClientName { get; set; } = string.Empty;
        
        /// <example>contact@acme.com</example>
        [Required(ErrorMessage = "Email is required.")]
        [StringLength(255, ErrorMessage = "Email cannot exceed 255 characters.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;
    }

}

