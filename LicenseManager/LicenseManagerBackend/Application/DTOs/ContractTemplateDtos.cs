using System.ComponentModel.DataAnnotations;
using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details of a contract template.</summary>
    /// <param name="Id">The template ID.</param>
    /// <param name="TemplateName">The template name.</param>
    /// <param name="ProductId">The product ID.</param>
    /// <param name="ProductName">The product name.</param>
    /// <param name="TemplateSchema">The JSON schema.</param>
    /// <param name="CreatedAt">The creation timestamp.</param>
    /// <param name="UsageCount">Number of licenses/contracts actively using this template. <example>0</example></param>
    public record ContractTemplateResponseDto(long Id, string TemplateName, long ProductId, string ProductName, string TemplateSchema, DateTime CreatedAt, int UsageCount = 0);

    /// <summary>Data for creating a contract template.</summary>
    public class CreateContractTemplateRequestDto
    {
        /// <example>Standard Edition</example>
        [Required(ErrorMessage = "Template Name is required.")]
        [StringLength(100, ErrorMessage = "Template Name cannot exceed 100 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Template Name cannot be empty or whitespace.")]
        public string TemplateName { get; set; } = string.Empty;

        /// <example>1</example>
        [Required(ErrorMessage = "Product ID is required.")]
        public long ProductId { get; set; }

        /// <example>[{"key":"Users","type":"number","required":true}]</example>
        [Required(ErrorMessage = "Template Schema is required.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Template Schema cannot be empty or whitespace.")]
        public string TemplateSchema { get; set; } = string.Empty;
    }

    /// <summary>Data for updating a contract template.</summary>
    public class UpdateContractTemplateRequestDto
    {
        /// <example>Standard Edition</example>
        [Required(ErrorMessage = "Template Name is required.")]
        [StringLength(100, ErrorMessage = "Template Name cannot exceed 100 characters.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Template Name cannot be empty or whitespace.")]
        public string TemplateName { get; set; } = string.Empty;

        /// <example>[{"key":"Users","type":"number","required":true}]</example>
        [Required(ErrorMessage = "Template Schema is required.")]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Template Schema cannot be empty or whitespace.")]
        public string TemplateSchema { get; set; } = string.Empty;
    }

}

