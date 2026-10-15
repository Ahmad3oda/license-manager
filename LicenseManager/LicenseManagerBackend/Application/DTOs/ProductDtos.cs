using System.ComponentModel.DataAnnotations;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details of a software product.</summary>
    public class ProductResponseDto
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public System.DateTime? ReleaseDate { get; set; }
        
        public int ClientCount { get; set; }
        public System.Collections.Generic.List<ProductClientResponseDto> Clients { get; set; } = new System.Collections.Generic.List<ProductClientResponseDto>();
    }

    /// <summary>Details of a client linked to a product.</summary>
    public class ProductClientResponseDto
    {
        public string ClientName { get; set; } = string.Empty;
        public string ClientCode { get; set; } = string.Empty;
        public string LicenseStatus { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string SerialStatus { get; set; } = string.Empty;
    }

    /// <summary>Data for creating a new product.</summary>
    public class CreateProductRequestDto
    {
        /// <example>Enterprise CRM</example>
        [Required(ErrorMessage = "Product Name is required.")]
        [StringLength(255, ErrorMessage = "Product Name cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Product Name cannot be empty or whitespace.")]
        public string ProductName { get; set; } = string.Empty;
        
        /// <example>CRM-ENT</example>
        [Required(ErrorMessage = "Product Code is required.")]
        [StringLength(50, ErrorMessage = "Product Code cannot exceed 50 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Product Code cannot be empty or whitespace.")]
        public string ProductCode { get; set; } = string.Empty;

        /// <example>Full suite Customer Relationship Management</example>
        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        /// <example>2026-07-20T10:00:00Z</example>
        public System.DateTime? ReleaseDate { get; set; }
    }

    /// <summary>Data for updating a product.</summary>
    public class UpdateProductRequestDto
    {
        /// <example>Enterprise CRM</example>
        [Required(ErrorMessage = "Product Name is required.")]
        [StringLength(255, ErrorMessage = "Product Name cannot exceed 255 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Product Name cannot be empty or whitespace.")]
        public string ProductName { get; set; } = string.Empty;

        /// <example>Full suite Customer Relationship Management</example>
        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        /// <example>2026-07-20T10:00:00Z</example>
        public System.DateTime? ReleaseDate { get; set; }
    }

}

