using System.ComponentModel.DataAnnotations;
using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details of a license contract.</summary>
    public class ContractResponseDto
    {
        public long Id { get; set; }
        public long IssuedLicenseId { get; set; }
        public long TemplateId { get; set; }
        public string TemplateName { get; set; } = string.Empty;
        public string TemplateSchema { get; set; } = string.Empty;
        public string ContractData { get; set; } = "{}";
        public DateTime? ExpiryDate { get; set; }
    }

    /// <summary>Data for updating a license contract.</summary>
    public class UpdateContractRequestDto
    {
        public long? TemplateId { get; set; }
        
        [Required]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Contract Data cannot be empty or whitespace.")]
        public string ContractData { get; set; } = "{}";
        
        public DateTime? ExpiryDate { get; set; }
    }

}

