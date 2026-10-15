using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Services
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _repository;

        public ProductService(IProductRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ProductResponseDto>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(p => MapToDto(p));
        }

        public async Task<ProductResponseDto?> GetByIdAsync(long id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;

            return new ProductResponseDto
            {
                ProductId = entity.ProductId,
                ProductName = entity.ProductName,
                ProductCode = entity.ProductCode,
                Description = entity.Description,
                ReleaseDate = entity.ReleaseDate
            };
        }

        public async Task<PagedResponseDto<ProductResponseDto>> GetPagedAsync(ProductPagedRequest request)
        {
            var result = await _repository.GetPagedAsync(request);
            return new PagedResponseDto<ProductResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = result.Items.Select(p => MapToDto(p))
            };
        }

        public async Task<ProductResponseDto> CreateAsync(CreateProductRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ProductCode))
                throw new ArgumentException("Product Code is required.");

            var all = await _repository.GetAllAsync();
            if (all.Any(x => x.ProductCode.Equals(dto.ProductCode, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Product Code must be unique.");
            if (all.Any(x => x.ProductName.Equals(dto.ProductName, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Product Name must be unique.");

            var entity = new Product
            {
                ProductName = dto.ProductName,
                ProductCode = dto.ProductCode,
                Description = dto.Description,
                ReleaseDate = dto.ReleaseDate
            };

            await _repository.AddAsync(entity);
            await _repository.SaveChangesAsync();

            return new ProductResponseDto
            {
                ProductId = entity.ProductId,
                ProductName = entity.ProductName,
                ProductCode = entity.ProductCode,
                Description = entity.Description,
                ReleaseDate = entity.ReleaseDate
            };
        }

        public async Task UpdateAsync(long id, UpdateProductRequestDto dto)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Product not found.");

            var all = await _repository.GetAllAsync();

            if (entity.ProductName != dto.ProductName)
            {
                if (all.Any(x => x.ProductId != id && x.ProductName.Equals(dto.ProductName, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Product Name must be unique.");
            }

            entity.ProductName = dto.ProductName;
            entity.Description = dto.Description;
            entity.ReleaseDate = dto.ReleaseDate;

            _repository.Update(entity);
            await _repository.SaveChangesAsync();
        }



        public async Task<ProductStatsResponseDto> GetStatsAsync()
        {
            var products = await _repository.GetAllAsync();

            int total = products.Count();
            int clients = products.SelectMany(p => p.ClientSerialNumbers?.Select(s => s.ClientId) ?? Enumerable.Empty<long>()).Distinct().Count();
            
            // To get licenses we'd look at serial numbers -> licenses
            int activeLicenses = products.SelectMany(p => p.ClientSerialNumbers?.SelectMany(s => s.IssuedLicenses ?? Enumerable.Empty<IssuedLicense>()) ?? Enumerable.Empty<IssuedLicense>()).Count(l => l.Status == "Running");
            int revokedLicenses = products.SelectMany(p => p.ClientSerialNumbers?.SelectMany(s => s.IssuedLicenses ?? Enumerable.Empty<IssuedLicense>()) ?? Enumerable.Empty<IssuedLicense>()).Count(l => l.Status == "Revoked");

            return new ProductStatsResponseDto
            {
                TotalProducts = total,
                TotalRegisteredClients = clients,
                ActiveLicenses = activeLicenses,
                RevokedLicenses = revokedLicenses
            };
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private ProductResponseDto MapToDto(Product p)
        {
            var serials = p.ClientSerialNumbers?.Where(cs => cs.Client != null).ToList() ?? new List<ClientSerialNumber>();
            var uniqueClientCount = serials.Select(cs => cs.ClientId).Distinct().Count();

            return new ProductResponseDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                ProductCode = p.ProductCode,
                Description = p.Description,
                ReleaseDate = p.ReleaseDate,
                ClientCount = uniqueClientCount,
                Clients = serials.Select(cs => 
                {
                    var license = cs.Client.IssuedLicenses?.FirstOrDefault(l => l.SerialNumberId == cs.SerialNumberId);
                    var licenseStatus = license != null ? (license.Status == "Running" ? "Active" : license.Status) : "Inactive";

                    return new ProductClientResponseDto
                    {
                        ClientName = cs.Client.ClientName,
                        ClientCode = cs.Client.ClientCode,
                        LicenseStatus = licenseStatus,
                        SerialNumber = cs.SerialNumber,
                        SerialStatus = string.IsNullOrWhiteSpace(cs.SerialStatus) ? "Unknown" : cs.SerialStatus
                    };
                }).ToList()
            };
        }
        public async Task DeleteAsync(long id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Product not found.");

            var inUse = await _repository.HasAnyLinkedRecordsAsync(id);
            if (inUse)
            {
                throw new InvalidOperationException("This product cannot be deleted because it is already linked to licensing records.");
            }

            _repository.Delete(entity);
            await _repository.SaveChangesAsync();
        }
    }
}


