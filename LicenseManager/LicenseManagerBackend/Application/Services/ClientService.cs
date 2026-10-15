using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Services
{
    public class ClientService : IClientService
    {
        private readonly IClientRepository _repository;
        private readonly IProductRepository _productRepo;
        private readonly IClientSerialNumberRepository _serialRepo;
        private readonly IGenericRepository<SerialNumberEvent> _serialEventRepo;
        private readonly IGenericRepository<ClientEvent> _clientEventRepo;

        public ClientService(
            IClientRepository repository,
            IProductRepository productRepo,
            IClientSerialNumberRepository serialRepo,
            IGenericRepository<SerialNumberEvent> serialEventRepo,
            IGenericRepository<ClientEvent> clientEventRepo)
        {
            _repository = repository;
            _productRepo = productRepo;
            _serialRepo = serialRepo;
            _serialEventRepo = serialEventRepo;
            _clientEventRepo = clientEventRepo;
        }

        public async Task<IEnumerable<ClientResponseDto>> GetAllAsync()
        {
            var clients = await _repository.GetAllAsync();
            return clients.Select(c => MapToDto(c));
        }

        public async Task<ClientResponseDto?> GetByIdAsync(long id)
        {
            var client = await _repository.GetByIdAsync(id);
            if (client == null) return null;
            return MapToDto(client);
        }

        public async Task<PagedResponseDto<ClientResponseDto>> GetPagedAsync(ClientPagedRequest request)
        {
            var result = await _repository.GetPagedAsync(request);
            return new PagedResponseDto<ClientResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = result.Items.Select(c => MapToDto(c))
            };
        }

        public async Task<ClientResponseDto> CreateAsync(CreateClientRequestDto dto)
        {
            var TempClientCode = "CUST-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpper();

            if (!string.IsNullOrWhiteSpace(dto.Email))
            {
                var existingByEmail = await _repository.GetByEmailIncludingDeletedAsync(dto.Email);
                if (existingByEmail != null)
                    throw new ArgumentException("A client with this email address already exists.");
            }

            var client = new Client
            {
                ClientName = dto.ClientName,
                ClientCode = TempClientCode,
                Email = dto.Email
            };

            await _repository.AddAsync(client);
            await _repository.SaveChangesAsync(); // save client

            return MapToDto(client);
        }

        public async Task UpdateAsync(long id, UpdateClientRequestDto dto)
        {
            var client = await _repository.GetByIdAsync(id);
            if (client == null) throw new KeyNotFoundException("Client not found.");


            if (client.Email != dto.Email && !string.IsNullOrWhiteSpace(dto.Email))
            {
                var existingByEmail = await _repository.GetByEmailIncludingDeletedAsync(dto.Email);
                if (existingByEmail != null)
                    throw new ArgumentException("A client with this email address already exists.");
            }

            client.ClientName = dto.ClientName;
            client.Email = dto.Email;

            _repository.Update(client);
            await _repository.SaveChangesAsync();
        }

        public async Task DeleteAsync(long id)
        {
            var client = await _repository.GetByIdAsync(id);
            if (client == null) throw new KeyNotFoundException("Client not found.");
            client.IsDeleted = true;
            client.DeletedAtUtc = DateTime.UtcNow;
            
            _repository.Update(client);
            await _repository.SaveChangesAsync();
        }

        public async Task ReactivateAsync(long id)
        {
            var client = await _repository.GetByIdIncludingDeletedAsync(id);
            if (client == null) throw new KeyNotFoundException("Client not found.");
            client.IsDeleted = false;
            client.DeletedAtUtc = null;
            
            _repository.Update(client);
            
            await _clientEventRepo.AddAsync(new ClientEvent
            {
                ClientId = client.ClientId,
                EventDate = DateTime.UtcNow,
                EventType = "ClientReactivated",
                Actor = "system", // In a real app, this comes from ClaimsPrincipal
                ActorRole = "System",
                Notes = $"Client {client.ClientCode} was reactivated."
            });

            await _repository.SaveChangesAsync();
        }



        public async Task<ClientStatsResponseDto> GetStatsAsync()
        {
            var clients = await _repository.GetAllAsync();
            
            int total = clients.Count();
            int active = clients.Count(c => c.ClientSerialNumbers != null && c.ClientSerialNumbers.Any(s => s.SerialStatus == "Active"));
            int inactive = total - active;
            int totalProducts = clients.Sum(c => c.ClientSerialNumbers?.Select(s => s.ProductId).Distinct().Count() ?? 0);

            return new ClientStatsResponseDto
            {
                TotalClients = total,
                ActiveClients = active,
                InactiveClients = inactive,
                TotalProductsLinked = totalProducts
            };
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private ClientResponseDto MapToDto(Client c)
        {
            return new ClientResponseDto
            {
                ClientId = c.ClientId,
                ClientName = c.ClientName,
                ClientCode = c.ClientCode,
                Email = c.Email,
                LinkedProducts = c.ClientSerialNumbers?
                    .Where(s => s.Product != null)
                    .Select(s => new ClientProductLinkDto
                    {
                        ProductId = s.ProductId,
                        ProductName = s.Product.ProductName,
                        SerialNumber = s.SerialNumber,
                        LicenseStatus = s.IssuedLicenses != null && s.IssuedLicenses.Any(l => l.Status == "Running") ? "Active" :
                                        (s.IssuedLicenses != null && s.IssuedLicenses.Any(l => l.Status == "Pending") ? "Pending" : "Inactive")
                    }).ToList() ?? new List<ClientProductLinkDto>(),
                LicenseStatus = c.IssuedLicenses != null && c.IssuedLicenses.Any(l => l.Status == "Running") ? "Active" :
                                (c.IssuedLicenses != null && c.IssuedLicenses.Any(l => l.Status == "Pending") ? "Pending" : "Inactive"),
                PrimarySerialNumber = c.ClientSerialNumbers?.OrderBy(s => s.SerialNumberId).FirstOrDefault()?.SerialNumber ?? "N/A",
                IsDeleted = c.IsDeleted
            };
        }
    }
}


