using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Services
{
    public class ClientSerialNumberService : IClientSerialNumberService
    {
        private readonly IClientSerialNumberRepository _repository;
        private readonly IClientRepository _clientRepo;
        private readonly IProductRepository _productRepo;
        private readonly IGenericRepository<SerialNumberEvent> _eventRepo;

        public ClientSerialNumberService(
            IClientSerialNumberRepository repository,
            IClientRepository clientRepo,
            IProductRepository productRepo,
            IGenericRepository<SerialNumberEvent> eventRepo)
        {
            _repository = repository;
            _clientRepo = clientRepo;
            _productRepo = productRepo;
            _eventRepo = eventRepo;
        }

        public async Task<IEnumerable<ClientSerialNumberResponseDto>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(s => new ClientSerialNumberResponseDto
            {
                SerialNumberId = s.SerialNumberId,
                ClientId = s.ClientId,
                ProductId = s.ProductId,
                SerialNumber = s.SerialNumber,
                SerialStatus = s.IssuedLicenses != null && s.IssuedLicenses.Any(l => l.Status == "Running") ? "Active" :
                               (s.IssuedLicenses != null && s.IssuedLicenses.Any(l => l.Status == "Pending") ? "Pending" : "Inactive"),
                MachineFingerprintHash = s.MachineFingerprintHash,
                CreatedAtUtc = s.CreatedAtUtc,
                ClientName = s.Client?.ClientName,
                ProductName = s.Product?.ProductName
            });
        }

        public async Task<ClientSerialNumberResponseDto?> GetByIdAsync(long id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;

            return new ClientSerialNumberResponseDto
            {
                SerialNumberId = entity.SerialNumberId,
                ClientId = entity.ClientId,
                ProductId = entity.ProductId,
                SerialNumber = entity.SerialNumber,
                SerialStatus = entity.IssuedLicenses != null && entity.IssuedLicenses.Any(l => l.Status == "Running") ? "Active" :
                               (entity.IssuedLicenses != null && entity.IssuedLicenses.Any(l => l.Status == "Pending") ? "Pending" : "Inactive"),
                MachineFingerprintHash = entity.MachineFingerprintHash,
                CreatedAtUtc = entity.CreatedAtUtc,
                ClientName = entity.Client?.ClientName,
                ProductName = entity.Product?.ProductName
            };
        }

        public async Task<PagedResponseDto<ClientSerialNumberResponseDto>> GetPagedAsync(SerialNumberPagedRequest request)
        {
            var result = await _repository.GetPagedAsync(request);
            return new PagedResponseDto<ClientSerialNumberResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = result.Items.Select(entity => new ClientSerialNumberResponseDto
                {
                    SerialNumberId = entity.SerialNumberId,
                    ClientId = entity.ClientId,
                    ProductId = entity.ProductId,
                    SerialNumber = entity.SerialNumber,
                    SerialStatus = entity.IssuedLicenses != null && entity.IssuedLicenses.Any(l => l.Status == "Running") ? "Active" :
                                   (entity.IssuedLicenses != null && entity.IssuedLicenses.Any(l => l.Status == "Pending") ? "Pending" : "Inactive"),
                    ClientName = entity.Client?.ClientName,
                    ProductName = entity.Product?.ProductName,
                    MachineFingerprintHash = entity.MachineFingerprintHash,
                    CreatedAtUtc = entity.CreatedAtUtc
                })
            };
        }



        public async Task<IEnumerable<SerialNumberEventDto>> GetEventsAsync(long id)
        {
            var events = await _eventRepo.FindAsync(e => e.SerialNumberId == id);
            return events.OrderByDescending(e => e.EventDate).Select(e => new SerialNumberEventDto
            {
                EventId = e.EventId,
                EventDate = e.EventDate,
                EventType = e.EventType,
                Actor = e.Actor,
                ActorRole = e.ActorRole,
                Notes = e.Notes
            });
        }

        public async Task<SerialNumberStatsDto> GetStatsAsync()
        {
            var serials = await _repository.GetAllWithLicensesAsync();
            return new SerialNumberStatsDto
            {
                TotalSerials = serials.Count(),
                Active = serials.Count(s => s.IssuedLicenses != null && s.IssuedLicenses.Any(l => l.Status == "Running")),
                LinkedToLicenses = serials.Count(s => s.IssuedLicenses != null && s.IssuedLicenses.Any()),
                LinkedToActiveLicenses = serials.Count(s => s.IssuedLicenses != null && s.IssuedLicenses.Any(l => l.Status == "Running")),
                Available = serials.Count(s => s.IssuedLicenses == null || !s.IssuedLicenses.Any())
            };
        }
    }
}


