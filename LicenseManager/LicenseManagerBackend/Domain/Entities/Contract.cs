using System;

namespace LicenseManagerBackend.Domain.Entities
{
    public class Contract
    {
        public long Id { get; set; }
        
        public long SerialNumberId { get; set; }
        public ClientSerialNumber SerialNumber { get; set; } = null!;
        
        public long ClientId { get; set; }
        public Client Client { get; set; } = null!;
        
        public long ProductId { get; set; }
        public Product Product { get; set; } = null!;
        
        public long TemplateId { get; set; }
        public ContractTemplate Template { get; set; } = null!;
        
        public string ContractData { get; set; } = "{}"; // JSON payload
        
        public DateTime IssuedAt { get; set; }
    }
}
