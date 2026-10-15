using System.Collections.Generic;

namespace LicenseManagerBackend.Domain.Entities
{
    public class Product
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductCode { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
        public DateTime? ReleaseDate { get; set; }

        public ICollection<ClientSerialNumber> ClientSerialNumbers { get; set; } = new List<ClientSerialNumber>();
    }
}
