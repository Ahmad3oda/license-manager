using System;
using System.Text;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.FileHandling;
using LicenseManagerBackend.Infrastructure.Cryptography;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace LicenseManagerBackend.Application.Services
{
    public class LicenseService : ILicenseService
    {
        private readonly ILicenseRepository _licenseRepository;
        private readonly ILicenseRequestRepository _licenseRequestRepository;
        private readonly IClientSerialNumberRepository _serialNumberRepository;
        private readonly IProductRepository _productRepository;
        private readonly IClientRepository _clientRepository;
        private readonly IRsaCryptoService _rsaCryptoService;
        private readonly IGenericRepository<LicenseEvent> _licenseEventRepo;
        private readonly IReqFileReader _reqFileReader;
        private readonly IFingerprintService _fingerprintService;
        private readonly ILicenseGenerationService _licenseGenService;
        private readonly IContractValidationService _contractValidationService;
        private readonly IGenericRepository<Contract> _contractRepo;
        private readonly IGenericRepository<ContractTemplate> _templateRepo;
        private readonly IGenericRepository<LicenseRequestEvent> _requestEventRepo;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LicenseService(
            ILicenseRepository licenseRepository,
            ILicenseRequestRepository licenseRequestRepository,
            IClientSerialNumberRepository serialNumberRepository,
            IProductRepository productRepository,
            IClientRepository clientRepository,
            IRsaCryptoService rsaCryptoService,
            IGenericRepository<LicenseEvent> licenseEventRepo,
            IReqFileReader reqFileReader,
            IFingerprintService fingerprintService,
            ILicenseGenerationService licenseGenService,
            IContractValidationService contractValidationService,
            IGenericRepository<Contract> contractRepo,
            IGenericRepository<ContractTemplate> templateRepo,
            IGenericRepository<LicenseRequestEvent> requestEventRepo,
            IHttpContextAccessor httpContextAccessor)
        {
            _licenseRepository = licenseRepository;
            _licenseRequestRepository = licenseRequestRepository;
            _serialNumberRepository = serialNumberRepository;
            _productRepository = productRepository;
            _clientRepository = clientRepository;
            _rsaCryptoService = rsaCryptoService;
            _licenseEventRepo = licenseEventRepo;
            _reqFileReader = reqFileReader;
            _fingerprintService = fingerprintService;
            _licenseGenService = licenseGenService;
            _contractValidationService = contractValidationService;
            _contractRepo = contractRepo;
            _templateRepo = templateRepo;
            _requestEventRepo = requestEventRepo;
            _httpContextAccessor = httpContextAccessor;
        }

        private (string Actor, string Role) GetCurrentUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user != null && user.Identity != null && user.Identity.IsAuthenticated)
            {
                var email = user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue(JwtRegisteredClaimNames.Email) ?? user.Identity.Name ?? "System";
                var username = email.Contains("@") ? email.Split('@')[0] : email;
                var role = user.FindFirstValue(ClaimTypes.Role) ?? "System";
                return (username, role);
            }
            return ("System", "System");
        }

        public async Task<PagedResponseDto<IssuedLicenseResponseDto>> GetPagedLicensesAsync(LicensePagedRequest request)
        {
            var result = await _licenseRepository.GetPagedAsync(request);
            var dtos = new List<IssuedLicenseResponseDto>();

            foreach (var item in result.Items)
            {
                var product = item.SerialNumber?.ProductId != null 
                    ? await _productRepository.GetByIdAsync(item.SerialNumber.ProductId) 
                    : null;

                dtos.Add(new IssuedLicenseResponseDto
                {
                    IssuedLicenseId = item.IssuedLicenseId,
                    ClientId = item.ClientId,
                    SerialNumberId = item.SerialNumberId,
                    LicenseRequestId = item.LicenseRequestId,
                    ActivationKey = item.ActivationKey,
                    Status = item.Status,
                    IssuedLicenseHash = item.IssuedLicenseHash,
                    ExpiryDate = item.ExpiryDate,
                    ChangedAt = item.ChangedAtUtc,
                    Client = item.Client != null ? new ClientResponseDto { 
                        ClientCode = item.Client.ClientCode,
                        ClientName = item.Client.ClientName
                    } : null,
                    SerialNumber = item.SerialNumber != null ? new ClientSerialNumberResponseDto 
                    { 
                        SerialNumber = item.SerialNumber.SerialNumber,
                        ProductName = product != null ? product.ProductName : "N/A",
                        ProductId = item.SerialNumber.ProductId
                    } : null,
                    LicenseRequest = item.LicenseRequest != null ? new LicenseRequestResponseDto { RequestCode = item.LicenseRequest.RequestCode } : null
                });
            }

            return new PagedResponseDto<IssuedLicenseResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = dtos
            };
        }

        public async Task<LicensePayloadDto> BindLicenseAsync(string activationKey, string machineFingerprint)
        {
            // 1. Validate Activation Key
            var license = await _licenseRepository.GetByActivationKeyAsync(activationKey);
            if (license == null)
            {
                throw new Exception("Invalid activation key.");
            }

            // 2. Process fingerprint
            byte[] fingerprintBytes;
            try
            {
                fingerprintBytes = Convert.FromBase64String(machineFingerprint);
            }
            catch
            {
                await _licenseEventRepo.AddAsync(new LicenseEvent
                {
                    IssuedLicenseId = license.IssuedLicenseId,
                    EventDate = DateTime.UtcNow,
                    EventType = "Failed Download",
                    OldStatus = license.Status,
                    NewStatus = license.Status,
                    Actor = "system",
                    ActorRole = "System",
                    Notes = "Binding failed: Invalid machine fingerprint format."
                });
                await _licenseEventRepo.SaveChangesAsync();
                throw new Exception("Invalid machine fingerprint format. Must be base64.");
            }

            // 3. Handle based on license status
            if (license.Status == "Running")
            {
                // ── Scenario 2: Already active — verify fingerprint matches ──
                var originalRequest = license.LicenseRequest;
                if (originalRequest == null)
                {
                    throw new Exception("Cannot verify license binding. Original request not found.");
                }

                var submittedFingerprintHash = Convert.ToBase64String(fingerprintBytes);
                if (originalRequest.MachineFingerprintHash != submittedFingerprintHash)
                {
                    await _licenseEventRepo.AddAsync(new LicenseEvent
                    {
                        IssuedLicenseId = license.IssuedLicenseId,
                        EventDate = DateTime.UtcNow,
                        EventType = "Failed Download",
                        OldStatus = license.Status,
                        NewStatus = license.Status,
                        Actor = "system",
                        ActorRole = "System",
                        Notes = "Binding failed: Machine fingerprint does not match the original binding."
                    });
                    await _licenseEventRepo.SaveChangesAsync();
                    throw new Exception("Machine fingerprint does not match the original binding. A rebind request is required.");
                }

                var contractData = license.Contract?.ContractData ?? "{}";
                contractData = InjectRemainingDuration(contractData, license.ExpiryDate);

                // Regenerate .lic for the same machine
                byte[] existingLicContent = await _licenseGenService.GenerateLicenseWithFingerprintAsync(
                    contractData, fingerprintBytes);

                if (string.IsNullOrEmpty(license.IssuedLicenseHash))
                {
                    license.IssuedLicenseHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(existingLicContent));
                    _licenseRepository.Update(license);
                    await _licenseRepository.SaveChangesAsync();
                }

                await _licenseEventRepo.AddAsync(new LicenseEvent
                {
                    IssuedLicenseId = license.IssuedLicenseId,
                    EventDate = DateTime.UtcNow,
                    EventType = "License Redownloaded",
                    OldStatus = "Running",
                    NewStatus = "Running",
                    Actor = "system",
                    ActorRole = "System",
                    Notes = "Client reactivated with same fingerprint. License file regenerated."
                });
                await _licenseEventRepo.SaveChangesAsync();

                return new LicensePayloadDto
                {
                    LicenseData = Convert.ToBase64String(existingLicContent)
                };
            }
            else if (license.Status == "Pending")
            {
                var originalRequest = license.LicenseRequest;
                if (originalRequest != null && !string.IsNullOrEmpty(originalRequest.MachineFingerprintHash))
                {
                    var submittedFingerprintHash = Convert.ToBase64String(fingerprintBytes);
                    if (originalRequest.MachineFingerprintHash != submittedFingerprintHash)
                    {
                        await _licenseEventRepo.AddAsync(new LicenseEvent
                        {
                            IssuedLicenseId = license.IssuedLicenseId,
                            EventDate = DateTime.UtcNow,
                            EventType = "Failed Download",
                            OldStatus = license.Status,
                            NewStatus = license.Status,
                            Actor = "system",
                            ActorRole = "System",
                            Notes = "Binding failed: Machine fingerprint does not match the requested binding."
                        });
                        await _licenseEventRepo.SaveChangesAsync();
                        throw new Exception("Machine fingerprint does not match the original request.");
                    }
                }

                var contractData = license.Contract?.ContractData ?? "{}";
                
                // Calculate ExpiryDate for the first time binding (or renewal activation)
                if (!string.IsNullOrWhiteSpace(contractData))
                {
                    try
                    {
                        var jsonObj = System.Text.Json.Nodes.JsonNode.Parse(contractData) as System.Text.Json.Nodes.JsonObject;
                        if (jsonObj != null && jsonObj.TryGetPropertyValue("duration", out var durationNode) && durationNode is System.Text.Json.Nodes.JsonObject durationObj)
                        {
                            if (durationObj.TryGetPropertyValue("type", out var typeNode) && typeNode?.ToString() == "limited")
                            {
                                int days = 0;
                                int hours = 0;
                                if (durationObj.TryGetPropertyValue("days", out var daysNode)) days = (int)daysNode;
                                if (durationObj.TryGetPropertyValue("hours", out var hoursNode)) hours = (int)hoursNode;
                                
                                license.ExpiryDate = DateTime.UtcNow.AddDays(days).AddHours(hours);
                            }
                        }
                    }
                    catch { /* Ignore parsing errors */ }
                }

                contractData = InjectRemainingDuration(contractData, license.ExpiryDate);

                // ── Normal first-time binding ──
                byte[] licContent = await _licenseGenService.GenerateLicenseWithFingerprintAsync(
                    contractData, fingerprintBytes);

                // Update License Status
                license.Status = "Running";
                license.IssuedLicenseHash = Convert.ToBase64String(
                    System.Security.Cryptography.SHA256.HashData(licContent));

                _licenseRepository.Update(license);
                await _licenseRepository.SaveChangesAsync();

                var actorInfo = GetCurrentUser();
                await _licenseEventRepo.AddAsync(new LicenseEvent
                {
                    IssuedLicenseId = license.IssuedLicenseId,
                    EventDate = DateTime.UtcNow,
                    EventType = "License Issued",
                    OldStatus = "Pending",
                    NewStatus = license.Status,
                    Actor = actorInfo.Actor,
                    ActorRole = actorInfo.Role,
                    Notes = $"License issued and registered automatically via request."
                });
                await _licenseEventRepo.SaveChangesAsync();

                return new LicensePayloadDto
                {
                    LicenseData = Convert.ToBase64String(licContent)
                };
            }
            else if (license.Status == "Revoked" || license.Status == "Expired")
            {
                throw new InvalidOperationException($"The license is {license.Status}. Please contact support to resolve this issue.");
            }
            else
            {
                throw new Exception($"License is in '{license.Status}' state and cannot be activated.");
            }
        }

        public async Task<IEnumerable<LicenseEventDto>> GetEventsAsync(long id)
        {
            var events = await _licenseEventRepo.FindAsync(e => e.IssuedLicenseId == id);
            return events.OrderByDescending(e => e.EventDate).Select(e => new LicenseEventDto
            {
                EventId = e.EventId,
                EventDate = e.EventDate,
                EventType = e.EventType,
                OldStatus = e.OldStatus,
                NewStatus = e.NewStatus,
                Actor = e.Actor,
                ActorRole = e.ActorRole,
                Notes = e.Notes
            });
        }
        public async Task ChangeStatusAsync(long id, string newStatus, string? reason = null)
        {
            if (newStatus != "Pending" && newStatus != "Running" && newStatus != "Revoked")
                throw new ArgumentException("Status must be 'Pending', 'Running', or 'Revoked'.");

            if (newStatus == "Revoked" && string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Reason cannot be empty when revoking a license.");

            var license = await _licenseRepository.GetByIdAsync(id);
            if (license == null) throw new KeyNotFoundException("License not found.");

            if (license.Status == "Expired" && (newStatus == "Pending" || newStatus == "Running"))
            {
                if (license.ExpiryDate.HasValue && license.ExpiryDate.Value <= DateTime.UtcNow)
                {
                    throw new InvalidOperationException("Cannot reactivate a license with an expiration date in the past. Please update the contract first.");
                }
            }

            var oldStatus = license.Status;
            if (oldStatus == newStatus) return;

            license.Status = newStatus;
            _licenseRepository.Update(license);
            await _licenseRepository.SaveChangesAsync();

            var actorInfo = GetCurrentUser();
            var notes = $"License status changed manually by admin.";
            if (newStatus == "Revoked") notes += $" Reason: {reason}";

            await _licenseEventRepo.AddAsync(new LicenseEvent
            {
                IssuedLicenseId = license.IssuedLicenseId,
                EventDate = DateTime.UtcNow,
                EventType = "Status Changed",
                OldStatus = oldStatus,
                NewStatus = newStatus,
                Actor = actorInfo.Actor,
                ActorRole = actorInfo.Role,
                Notes = notes
            });
            await _licenseEventRepo.SaveChangesAsync();
        }

        public async Task<LicenseStatsDto> GetStatsAsync()
        {
            var licenses = await _licenseRepository.GetAllAsync();
            return new LicenseStatsDto
            {
                TotalLicenses = licenses.Count(),
                Running = licenses.Count(l => l.Status == "Running"),
                Pending = licenses.Count(l => l.Status == "Pending"),
                Revoked = licenses.Count(l => l.Status == "Revoked"),
                Expired = licenses.Count(l => l.Status == "Expired")
            };
        }

        public async Task<ContractResponseDto> GetContractAsync(long issuedLicenseId)
        {
            var license = await _licenseRepository.GetByIdAsync(issuedLicenseId);
            if (license == null) throw new KeyNotFoundException("License not found.");

            if (!license.ContractId.HasValue)
                throw new InvalidOperationException("License does not have an associated contract.");

            var contract = await _contractRepo.GetByIdAsync(license.ContractId.Value);
            if (contract == null) throw new KeyNotFoundException("Contract not found.");

            var template = await _templateRepo.GetByIdAsync(contract.TemplateId);
            
            return new ContractResponseDto
            {
                Id = contract.Id,
                IssuedLicenseId = issuedLicenseId,
                TemplateId = contract.TemplateId,
                TemplateName = template?.TemplateName ?? "Unknown",
                TemplateSchema = template?.TemplateSchema ?? "[]",
                ContractData = contract.ContractData,
                ExpiryDate = license.ExpiryDate
            };
        }

        public async Task UpdateContractAsync(long issuedLicenseId, UpdateContractRequestDto dto)
        {
            var license = await _licenseRepository.GetByIdAsync(issuedLicenseId);
            if (license == null) throw new KeyNotFoundException("License not found.");

            if (!license.ContractId.HasValue)
                throw new InvalidOperationException("License does not have an associated contract.");

            var contract = await _contractRepo.GetByIdAsync(license.ContractId.Value);
            if (contract == null) throw new KeyNotFoundException("Contract not found.");

            var oldTemplate = await _templateRepo.GetByIdAsync(contract.TemplateId);
            string oldTemplateName = oldTemplate?.TemplateName ?? "Unknown";

            bool templateChanged = false;
            string newTemplateName = string.Empty;

            if (dto.TemplateId.HasValue && dto.TemplateId.Value != contract.TemplateId)
            {
                var newTemplate = await _templateRepo.GetByIdAsync(dto.TemplateId.Value);
                if (newTemplate == null) throw new KeyNotFoundException("The selected Contract Template was not found.");
                
                var newTemplateSchema = newTemplate.TemplateSchema ?? "[]";
                _contractValidationService.ValidateContract(newTemplateSchema, dto.ContractData);

                contract.TemplateId = newTemplate.Id;
                newTemplateName = newTemplate.TemplateName;
                templateChanged = true;
            }
            else
            {
                var currentTemplateSchema = oldTemplate?.TemplateSchema ?? "[]";
                _contractValidationService.ValidateContract(currentTemplateSchema, dto.ContractData);
            }

            contract.ContractData = dto.ContractData;
            _contractRepo.Update(contract);

            bool durationChanged = license.ExpiryDate != dto.ExpiryDate;
            if (durationChanged)
            {
                license.ExpiryDate = dto.ExpiryDate;
            }

            license.IssuedLicenseHash = string.Empty;
            _licenseRepository.Update(license);

            await _contractRepo.SaveChangesAsync();
            await _licenseRepository.SaveChangesAsync();

            string notes = "Contract data was updated manually.";
            if (templateChanged)
            {
                notes = $"Contract Template changed from '{oldTemplateName}' to '{newTemplateName}'. Contract data updated manually.";
                if (durationChanged) notes += " License duration was also updated.";
            }
            else if (durationChanged)
            {
                notes = "Contract data and license duration updated manually.";
            }

            var actorInfo = GetCurrentUser();
            await _licenseEventRepo.AddAsync(new LicenseEvent
            {
                IssuedLicenseId = issuedLicenseId,
                EventDate = DateTime.UtcNow,
                EventType = "Contract Updated",
                OldStatus = license.Status,
                NewStatus = license.Status,
                Actor = actorInfo.Actor,
                ActorRole = actorInfo.Role,
                Notes = notes
            });
            await _licenseEventRepo.SaveChangesAsync();
        }

        public async Task<(byte[] FileContents, string FileName)> DownloadLicenseAsync(long id)
        {
            var license = await _licenseRepository.GetByIdWithDetailsAsync(id);
            if (license == null) throw new KeyNotFoundException("License not found.");

            if (!license.ContractId.HasValue)
                throw new InvalidOperationException("License does not have an associated contract.");

            var contract = await _contractRepo.GetByIdAsync(license.ContractId.Value);
            if (contract == null) throw new KeyNotFoundException("Contract not found.");

            string contractData = contract.ContractData ?? "{}";

            if (license.Status == "Running" || license.Status == "Expired")
            {
                contractData = InjectRemainingDuration(contractData, license.ExpiryDate);
            }

            if (string.IsNullOrEmpty(license.LicenseRequest?.MachineFingerprintHash))
                throw new InvalidOperationException("License request does not have a machine fingerprint.");

            byte[] fingerprintBytes;
            try
            {
                fingerprintBytes = Convert.FromBase64String(license.LicenseRequest.MachineFingerprintHash);
            }
            catch
            {
                throw new InvalidOperationException("Invalid machine fingerprint format.");
            }

            byte[] licContent = await _licenseGenService.GenerateLicenseWithFingerprintAsync(contractData, fingerprintBytes);

            var existingEvents = await _licenseEventRepo.FindAsync(e => e.IssuedLicenseId == license.IssuedLicenseId);
            var lastEvent = existingEvents.OrderByDescending(e => e.EventDate).FirstOrDefault();

            if (lastEvent == null || lastEvent.EventType != "License Downloaded")
            {
                var actorInfo = GetCurrentUser();
                await _licenseEventRepo.AddAsync(new LicenseEvent
                {
                    IssuedLicenseId = license.IssuedLicenseId,
                    EventDate = DateTime.UtcNow,
                    EventType = "License Downloaded",
                    OldStatus = license.Status,
                    NewStatus = license.Status,
                    Actor = actorInfo.Actor,
                    ActorRole = actorInfo.Role,
                    Notes = "Admin manually downloaded the generated license (.lic) file."
                });
                await _licenseEventRepo.SaveChangesAsync();
            }

            string fileName = $"{license.SerialNumber?.SerialNumber ?? $"License_{id}"}.lic";

            return (licContent, fileName);
        }
        private string InjectRemainingDuration(string contractDataJson, DateTime? expiryDate)
        {
            if (string.IsNullOrWhiteSpace(contractDataJson) || !expiryDate.HasValue)
                return contractDataJson;

            try
            {
                var diff = expiryDate.Value - DateTime.UtcNow;
                long remainingDays = diff.TotalDays > 0 ? (long)Math.Ceiling(diff.TotalDays) : 0;

                var jsonObj = System.Text.Json.Nodes.JsonNode.Parse(contractDataJson) as System.Text.Json.Nodes.JsonObject;
                if (jsonObj != null)
                {
                    var keys = jsonObj.Select(k => k.Key).ToList();
                    var durationKey = keys.FirstOrDefault(k => k.Contains("duration", StringComparison.OrdinalIgnoreCase) || k.Contains("days", StringComparison.OrdinalIgnoreCase));
                    
                    if (durationKey != null)
                    {
                        jsonObj[durationKey] = remainingDays;
                    }
                    else
                    {
                        // Fallback: If no field with "duration" or "days" in its name exists, inject "DurationDays"
                        jsonObj["DurationDays"] = remainingDays;
                    }

                    return jsonObj.ToJsonString();
                }
            }
            catch
            {
                // Ignore parsing errors and return original
            }

            return contractDataJson;
        }
    }
}


