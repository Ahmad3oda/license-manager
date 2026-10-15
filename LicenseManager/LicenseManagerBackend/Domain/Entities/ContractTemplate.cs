using System;

namespace LicenseManagerBackend.Domain.Entities
{
    public class ContractTemplate
    {
        public long Id { get; set; }
        
        public long ProductId { get; set; }
        public Product Product { get; set; } = null!;
        
        public string TemplateName { get; set; } = string.Empty;
        
        public string TemplateSchema { get; set; } = "[]"; // JSON schema representation
        public DateTime CreatedAt { get; set; }
    }
}
