using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Transactions;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.FileHandling;
using LicenseManagerBackend.Infrastructure.Cryptography;
using System.IO;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagerBackend.Application.Services
{
    public class LicenseRequestService : ILicenseRequestService
    {
        private readonly ILicenseRequestRepository _repository;
        private readonly IClientRepository _clientRepo;
        private readonly IClientSerialNumberRepository _serialRepo;
        private readonly IProductRepository _productRepo;
        private readonly IMailService _mailService;
        private readonly ILicenseRepository _licenseRepository;
        private readonly IGenericRepository<LicenseEvent> _licenseEventRepo;
        private readonly IGenericRepository<SerialNumberEvent> _serialEventRepo;
        private readonly IGenericRepository<LicenseRequestEvent> _requestEventRepo;
        private readonly IReqFileReader _reqFileReader;
        private readonly IFingerprintService _fingerprintService;
        private readonly IContractValidationService _contractValidationService;
        private readonly IGenericRepository<ContractTemplate> _templateRepo;
        private readonly IGenericRepository<Contract> _contractRepo;
        private readonly INotificationService _notificationService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LicenseRequestService(
            ILicenseRequestRepository repository,
            IClientRepository clientRepo,
            IClientSerialNumberRepository serialRepo,
            IProductRepository productRepo,
            IMailService mailService,
            ILicenseRepository licenseRepository,
            IGenericRepository<LicenseEvent> licenseEventRepo,
            IGenericRepository<SerialNumberEvent> serialEventRepo,
            IGenericRepository<LicenseRequestEvent> requestEventRepo,
            IReqFileReader reqFileReader,
            IFingerprintService fingerprintService,
            IContractValidationService contractValidationService,
            IGenericRepository<ContractTemplate> templateRepo,
            IGenericRepository<Contract> contractRepo,
            INotificationService notificationService,
            IHttpContextAccessor httpContextAccessor)
        {
            _repository = repository;
            _clientRepo = clientRepo;
            _serialRepo = serialRepo;
            _productRepo = productRepo;
            _mailService = mailService;
            _licenseRepository = licenseRepository;
            _licenseEventRepo = licenseEventRepo;
            _serialEventRepo = serialEventRepo;
            _requestEventRepo = requestEventRepo;
            _reqFileReader = reqFileReader;
            _fingerprintService = fingerprintService;
            _contractValidationService = contractValidationService;
            _templateRepo = templateRepo;
            _contractRepo = contractRepo;
            _notificationService = notificationService;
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

        public async Task<IEnumerable<LicenseRequestResponseDto>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(r => new LicenseRequestResponseDto
            {
                LicenseRequestId = r.LicenseRequestId,
                RequestCode = r.RequestCode,
                ClientId = r.ClientId,
                SerialNumberId = r.SerialNumberId,
                RequestSource = r.RequestSource,
                RequestType = r.RequestType,
                MachineFingerprintHash = r.MachineFingerprintHash,
                ClientName = r.Client?.ClientName,
                SerialNumber = r.SerialNumber?.SerialNumber,
                ProductId = r.SerialNumber?.ProductId ?? 0,
                ProductName = r.SerialNumber?.Product?.ProductName
            });
        }

        public async Task<LicenseRequestResponseDto?> GetByIdAsync(long id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;

            return new LicenseRequestResponseDto
            {
                LicenseRequestId = entity.LicenseRequestId,
                ClientId = entity.ClientId,
                SerialNumberId = entity.SerialNumberId,
                RequestCode = entity.RequestCode,
                RequestStatus = entity.RequestStatus,
                RequestSource = entity.RequestSource,
                RequestType = entity.RequestType,
                MachineFingerprintHash = entity.MachineFingerprintHash,
                ClientName = entity.Client?.ClientName,
                SerialNumber = entity.SerialNumber?.SerialNumber,
                ProductId = entity.SerialNumber?.ProductId ?? 0,
                ProductName = entity.SerialNumber?.Product?.ProductName
            };
        }

        public async Task<PagedResponseDto<LicenseRequestResponseDto>> GetPagedAsync(LicenseRequestPagedRequest request)
        {
            var result = await _repository.GetPagedAsync(request);
            return new PagedResponseDto<LicenseRequestResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = result.Items.Select(entity => new LicenseRequestResponseDto
                {
                    LicenseRequestId = entity.LicenseRequestId,
                    ClientId = entity.ClientId,
                    SerialNumberId = entity.SerialNumberId,
                    RequestCode = entity.RequestCode,
                    RequestStatus = entity.RequestStatus,
                    RequestSource = entity.RequestSource,
                    RequestType = entity.RequestType,
                    MachineFingerprintHash = entity.MachineFingerprintHash,
                    ClientName = entity.Client?.ClientName,
                    SerialNumber = entity.SerialNumber?.SerialNumber,
                    ProductId = entity.SerialNumber?.ProductId ?? 0,
                    ProductName = entity.SerialNumber?.Product?.ProductName
                })
            };
        }



        public async Task<RenewalContextDto?> GetRenewalContextAsync(long requestId)
        {
            var request = await _repository.GetByIdAsync(requestId);
            if (request == null || request.RequestType != "Renew") return null;

            var allLicenses = await _licenseRepository.GetAllAsync();
            var license = allLicenses.FirstOrDefault(l => l.SerialNumberId == request.SerialNumberId);
            if (license == null) return null;

            if (license.ContractId.HasValue)
            {
                var contract = await _contractRepo.GetByIdAsync(license.ContractId.Value);
                if (contract != null)
                {
                    return new RenewalContextDto
                    {
                        TemplateId = contract.TemplateId,
                        ContractData = contract.ContractData,
                        ExpiryDate = license.ExpiryDate
                    };
                }
            }

            return null;
        }

        public async Task<RegisterLicenseResponseDto> RegisterAsync(RegisterLicenseRequestDto dto, string? excludeConnectionId = null)
        {
            var productList = await _productRepo.GetAllAsync();
            var product = productList.FirstOrDefault(p => p.ProductName == dto.ProductName);
            if (product == null) throw new ArgumentException("Associated product does not exist.");

            byte[] reqBytes = Convert.FromBase64String(dto.ReqFileBase64);
            using var ms = new MemoryStream(reqBytes);
            var machineInfo = await _reqFileReader.ReadAsync(ms);
            var fingerprintBytes = _fingerprintService.GenerateMachineFingerprint(machineInfo.ProcessorId, machineInfo.BaseboardId);
            var fingerprintHash = Convert.ToBase64String(fingerprintBytes);

            RegisterLicenseResponseDto result;
            LicenseRequestNotificationDto? notificationPayload = null;

            using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
            {
                var client = await _clientRepo.GetByEmailIncludingDeletedAsync(dto.ClientEmail);

                if (client != null)
                {
                    if (client.IsDeleted)
                    {
                        scope.Complete();
                        throw new InvalidOperationException("Client is inactive and cannot request licenses.");
                    }

                    if (!string.Equals(client.ClientName, dto.ClientName, StringComparison.OrdinalIgnoreCase))
                    {
                        scope.Complete();
                        throw new ArgumentException("The email address is already registered to another client.");
                    }
                }
                else
                {
                    client = new Client
                    {
                        ClientName = dto.ClientName,
                        ClientCode = "CUST-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpper(),
                        Email = dto.ClientEmail
                    };
                    await _clientRepo.AddAsync(client);
                    await _clientRepo.SaveChangesAsync();
                }

                var allSerials = await _serialRepo.GetAllAsync();
                var serial = allSerials.FirstOrDefault(s => s.ClientId == client.ClientId && s.ProductId == product.ProductId && s.MachineFingerprintHash == fingerprintHash);
                var allRequests = await _repository.GetAllAsync();

                bool isExistingSerialNumber = serial != null;
                LicenseRequest existingPendingRequest = null;
                IssuedLicense existingLicense = null;

                if (isExistingSerialNumber)
                {
                    var allLicenses = await _licenseRepository.GetAllAsync();
                    existingLicense = allLicenses.FirstOrDefault(l => l.SerialNumberId == serial.SerialNumberId);
                    
                    if (existingLicense != null)
                    {
                        if (existingLicense.Status == "Pending")
                        {
                            scope.Complete();
                            throw new InvalidOperationException("A request is already sent. Please check your email for the activation key.");
                        }
                        
                        if (existingLicense.Status == "Running")
                        {
                            scope.Complete();
                            throw new InvalidOperationException("The license is currently active. A renewal request can only be submitted if the license is revoked.");
                        }
                    }

                    existingPendingRequest = allRequests.FirstOrDefault(r => r.SerialNumberId == serial.SerialNumberId && r.RequestStatus == "Pending");
                }

                if (existingPendingRequest != null)
                {
                    scope.Complete();
                    throw new InvalidOperationException("A request is already sent. Please wait for approval.");
                }

                if (serial == null)
                {
                    var requestCode = $"REQ-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";
                    var serialNumberString = $"{client.ClientCode}-{product.ProductCode}-{requestCode}";

                    serial = new ClientSerialNumber
                    {
                        ClientId = client.ClientId,
                        ProductId = product.ProductId,
                        MachineFingerprintHash = fingerprintHash,
                        SerialNumber = serialNumberString,
                        SerialStatus = "Active",
                        CreatedAtUtc = DateTime.UtcNow
                    };

                    await _serialRepo.AddAsync(serial);

                    await _serialEventRepo.AddAsync(new SerialNumberEvent
                    {
                        SerialNumber = serial,
                        EventDate = DateTime.UtcNow,
                        EventType = "Created",
                        Actor = "system",
                        ActorRole = "System",
                        Notes = "Serial automatically generated for new machine registration."
                    });
                    await _serialRepo.SaveChangesAsync();
                }

                string requestType;
                string responseMessage;
                string requestStatus = client.IsDeleted ? "Rejected" : "Pending";

                if (existingLicense != null)
                {
                    requestType = "Renew";
                    responseMessage = client.IsDeleted ? "Client is inactive and cannot renew licenses." : "A renewal request has been submitted for your license. You will receive a new activation key via email once approved.";
                }
                else
                {
                    requestType = "Activate";
                    responseMessage = client.IsDeleted ? "Client is inactive and cannot request licenses." : "Your license request has been submitted. You will receive an activation key via email once approved.";
                }

                var newRequestCode = GenerateRequestCode();
                var entity = new LicenseRequest
                {
                    RequestCode = newRequestCode,
                    ClientId = client.ClientId,
                    SerialNumberId = serial.SerialNumberId,
                    RequestSource = dto.RequestSource,
                    RequestType = requestType,
                    MachineFingerprintHash = fingerprintHash,
                    RequestStatus = requestStatus
                };

                await _repository.AddAsync(entity);
                await _repository.SaveChangesAsync();

                var actorInfo = GetCurrentUser();
                await _requestEventRepo.AddAsync(new LicenseRequestEvent
                {
                    LicenseRequestId = entity.LicenseRequestId,
                    EventDate = DateTime.UtcNow,
                    EventType = client.IsDeleted ? "RequestRejected" : "RequestCreated",
                    OldStatus = "",
                    NewStatus = requestStatus,
                    Actor = actorInfo.Actor,
                    ActorRole = actorInfo.Role,
                    Notes = client.IsDeleted 
                        ? $"Request rejected because the client is deactivated. Request type: {requestType}."
                        : $"Request type: {requestType}. Client: {client.ClientCode}, Product: {product.ProductCode}."
                });
                await _requestEventRepo.SaveChangesAsync();

                // Build result and notification payload from already-loaded in-memory data.
                // MUST be done before scope.Complete() — no DB calls after that point.
                result = new RegisterLicenseResponseDto
                {
                    RequestStatus = requestStatus,
                    RequestType = requestType,
                    RequestCode = newRequestCode,
                    Message = responseMessage
                };

                if (!client.IsDeleted && requestStatus == "Pending")
                {
                    // Count using the already-loaded allRequests list plus the newly added entity (in memory)
                    var pendingCount = allRequests.Count(r => r.RequestStatus == "Pending") + 1; // +1 for the new request
                    var stats = new LicenseRequestStatsDto
                    {
                        TotalRequests = allRequests.Count() + 1,
                        PendingRequests = pendingCount,
                        ApprovedRequests = allRequests.Count(r => r.RequestStatus == "Approved"),
                        RejectedRequests = allRequests.Count(r => r.RequestStatus == "Rejected")
                    };

                    notificationPayload = new LicenseRequestNotificationDto
                    {
                        Request = new LicenseRequestResponseDto
                        {
                            LicenseRequestId = entity.LicenseRequestId,
                            RequestCode = entity.RequestCode,
                            ClientId = entity.ClientId,
                            SerialNumberId = entity.SerialNumberId,
                            RequestSource = entity.RequestSource ?? "API",
                            RequestType = entity.RequestType,
                            MachineFingerprintHash = entity.MachineFingerprintHash,
                            RequestStatus = entity.RequestStatus,
                            ClientName = client.ClientName,
                            SerialNumber = serial.SerialNumber,
                            ProductId = product.ProductId,
                            ProductName = product.ProductName
                        },
                        PendingCount = pendingCount,
                        Stats = stats,
                        Timestamp = DateTime.UtcNow
                    };
                }

                scope.Complete();
                // using block closes here — transaction is now fully committed.

                if (client.IsDeleted)
                    throw new InvalidOperationException(responseMessage);
            }

            // Transaction is committed. Safe to broadcast SignalR — completely outside the TransactionScope.
            if (notificationPayload != null)
            {
                _ = Task.Run(async () =>
                {
                    try { await _notificationService.NotifyLicenseRequestCreatedAsync(notificationPayload, excludeConnectionId); }
                    catch (Exception ex) { Console.Error.WriteLine($"[SignalR] Failed to broadcast LicenseRequestCreated: {ex.Message}"); }
                });
            }

            return result;
        }

        public async Task ApproveAsync(long requestId, ApproveLicenseRequestDto dto)
        {
            await _mailService.ValidateSmtpConfigurationAsync();

            var request = await _repository.GetByIdAsync(requestId);
            if (request == null) throw new KeyNotFoundException("License request not found.");
            if (request.RequestStatus != "Pending") 
                throw new InvalidOperationException($"Cannot approve request in status: {request.RequestStatus}");

            using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            try
            {
                var client = await _clientRepo.GetByIdAsync(request.ClientId);
            var serial = await _serialRepo.GetByIdAsync(request.SerialNumberId);
            if (serial == null) throw new KeyNotFoundException("Serial number not found.");
            var product = await _productRepo.GetByIdAsync(serial.ProductId);

            var oldStatus = request.RequestStatus;

            var allLicenses = await _licenseRepository.GetAllAsync();
            var license = allLicenses.FirstOrDefault(l => l.SerialNumberId == request.SerialNumberId);
            var oldLicenseStatus = license?.Status ?? "None";

            string finalKey;
            string licenseAction = "issued";

            if (license == null)
            {
                finalKey = $"ACT-{Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper()}-{Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper()}-{Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper()}";
                license = new IssuedLicense
                {
                    ClientId = request.ClientId,
                    SerialNumberId = request.SerialNumberId,
                    LicenseRequestId = request.LicenseRequestId,
                    ActivationKey = finalKey,
                    Status = "Pending",
                    ExpiryDate = dto.ExpiryDate
                };
                await _licenseRepository.AddAsync(license);
            }
            else
            {
                licenseAction = "updated";
                finalKey = license.ActivationKey;
                
                license.IssuedLicenseHash = string.Empty;
                
                license.ExpiryDate = dto.ExpiryDate;
                license.Status = "Pending";
                license.LicenseRequestId = request.LicenseRequestId;
                _licenseRepository.Update(license);
            }

            var template = await _templateRepo.GetByIdAsync(dto.TemplateId);
            if (template == null) throw new ArgumentException("Selected Contract Template not found.");

            _contractValidationService.ValidateContract(template.TemplateSchema, dto.ContractData);

            if (license.ContractId.HasValue)
            {
                var existingContract = await _contractRepo.GetByIdAsync(license.ContractId.Value);
                if (existingContract != null)
                {
                    existingContract.TemplateId = template.Id;
                    existingContract.ContractData = dto.ContractData;
                    _contractRepo.Update(existingContract);
                    await _contractRepo.SaveChangesAsync();
                }
                else
                {
                    var contract = new Contract
                    {
                        SerialNumberId = request.SerialNumberId,
                        ClientId = request.ClientId,
                        ProductId = serial.ProductId,
                        TemplateId = template.Id,
                        ContractData = dto.ContractData,
                        IssuedAt = DateTime.UtcNow
                    };
                    await _contractRepo.AddAsync(contract);
                    await _contractRepo.SaveChangesAsync(); // Save to get Id
                    license.ContractId = contract.Id;
                }
            }
            else
            {
                var contract = new Contract
                {
                    SerialNumberId = request.SerialNumberId,
                    ClientId = request.ClientId,
                    ProductId = serial.ProductId,
                    TemplateId = template.Id,
                    ContractData = dto.ContractData,
                    IssuedAt = DateTime.UtcNow
                };
                await _contractRepo.AddAsync(contract);
                await _contractRepo.SaveChangesAsync(); // Save to get Id
                license.ContractId = contract.Id;
            }

            _licenseRepository.Update(license);

            request.RequestStatus = "Approved";
            _repository.Update(request);

            await _repository.SaveChangesAsync();
            await _licenseRepository.SaveChangesAsync();

            var actorInfo = GetCurrentUser();
            await _licenseEventRepo.AddAsync(new LicenseEvent
            {
                IssuedLicenseId = license.IssuedLicenseId,
                EventDate = DateTime.UtcNow,
                EventType = licenseAction == "issued" ? "License Issued" : "License Updated",
                OldStatus = oldLicenseStatus,
                NewStatus = "Pending",
                Actor = actorInfo.Actor,
                ActorRole = actorInfo.Role,
                Notes = $"Request approved ({request.RequestType}). License {licenseAction} for pending."
            });
            await _licenseEventRepo.SaveChangesAsync();

            await _requestEventRepo.AddAsync(new LicenseRequestEvent
            {
                LicenseRequestId = request.LicenseRequestId,
                EventDate = DateTime.UtcNow,
                EventType = "RequestApproved",
                OldStatus = oldStatus,
                NewStatus = "Approved",
                Actor = actorInfo.Actor,
                ActorRole = actorInfo.Role,
                Notes = $"Request approved. License {licenseAction}."
            });
            await _requestEventRepo.SaveChangesAsync();

            if (client != null)
            {
                try
                {
                    await SendActivationEmail(client, product, finalKey);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Business operation aborted: The email could not be sent. Please check the SMTP configuration or network connection.", ex);
                }
            }

            // Calculate stats before transaction completes
            var allRequests = await _repository.GetAllAsync();
            var stats = new LicenseRequestStatsDto
            {
                TotalRequests = allRequests.Count(),
                PendingRequests = allRequests.Count(r => r.RequestStatus == "Pending"),
                ApprovedRequests = allRequests.Count(r => r.RequestStatus == "Approved"),
                RejectedRequests = allRequests.Count(r => r.RequestStatus == "Rejected")
            };

            var notificationPayload = new LicenseRequestStatusChangedDto
            {
                RequestId = request.LicenseRequestId,
                NewStatus = "Approved",
                PendingCount = stats.PendingRequests,
                Stats = stats,
                Timestamp = DateTime.UtcNow
            };

            scope.Complete();
            scope.Dispose(); // Manually end the transaction scope before broadcasting

            // Transaction is committed. Safe to broadcast SignalR.
            _ = Task.Run(async () =>
            {
                try
                {
                    await _notificationService.NotifyLicenseRequestStatusChangedAsync(notificationPayload);
                }
                catch (Exception ex) { Console.Error.WriteLine($"[SignalR] Failed to broadcast LicenseRequestStatusChanged (Approved): {ex.Message}"); }
            });
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("The license request status was already changed by another user.");
            }
        }

        public async Task RejectAsync(long requestId, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason cannot be empty.");

            var request = await _repository.GetByIdAsync(requestId);
            if (request == null) throw new KeyNotFoundException("License request not found.");
            if (request.RequestStatus != "Pending") 
                throw new InvalidOperationException($"Cannot reject request in status: {request.RequestStatus}");

            var client = await _clientRepo.GetByIdAsync(request.ClientId);
            var serial = await _serialRepo.GetByIdAsync(request.SerialNumberId);
            var product = serial != null ? await _productRepo.GetByIdAsync(serial.ProductId) : null;

            bool willSendEmail = client != null && !string.IsNullOrWhiteSpace(client.Email);
            if (willSendEmail)
            {
                await _mailService.ValidateSmtpConfigurationAsync();
            }

            using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            try
            {
                var oldStatus = request.RequestStatus;

                request.RequestStatus = "Rejected";
                _repository.Update(request);
                await _repository.SaveChangesAsync();

                var allLicenses = await _licenseRepository.GetAllAsync();
                var existingLicense = allLicenses.FirstOrDefault(l => l.SerialNumberId == request.SerialNumberId);

                var actorInfo = GetCurrentUser();

                if (existingLicense != null && existingLicense.Status == "Running")
                {
                    var oldLicenseStatus = existingLicense.Status;
                    existingLicense.Status = "Revoked";
                    _licenseRepository.Update(existingLicense);
                    await _licenseRepository.SaveChangesAsync();

                    await _licenseEventRepo.AddAsync(new LicenseEvent
                    {
                        IssuedLicenseId = existingLicense.IssuedLicenseId,
                        EventDate = DateTime.UtcNow,
                        EventType = "License Revoked",
                        OldStatus = oldLicenseStatus,
                        NewStatus = "Revoked",
                        Actor = actorInfo.Actor,
                        ActorRole = actorInfo.Role,
                        Notes = $"License automatically revoked due to rejection of request {request.RequestCode}. Reason: {reason}"
                    });
                    await _licenseEventRepo.SaveChangesAsync();
                }

                await _requestEventRepo.AddAsync(new LicenseRequestEvent
                {
                    LicenseRequestId = request.LicenseRequestId,
                    EventDate = DateTime.UtcNow,
                    EventType = "RequestRejected",
                    OldStatus = oldStatus,
                    NewStatus = "Rejected",
                    Actor = actorInfo.Actor,
                    ActorRole = actorInfo.Role,
                    Notes = $"Request rejected. Reason: {reason}"
                });
                await _requestEventRepo.SaveChangesAsync();

                if (client != null && willSendEmail)
                {
                    try
                    {
                        var body = $@"
                            <h2>Your License Request has been Rejected</h2>
                            <p>Dear {client.ClientName},</p>
                            <p>Your license request for <strong>{product?.ProductName}</strong> has been rejected.</p>
                            <p>Reason: {reason}</p>
                            <br/>
                            <p>Please contact support if you have any questions.</p>
                        ";

                        await _mailService.SendEmailAsync(new EmailMessage
                        {
                            To = client.Email!,
                            Subject = "License Request Rejected",
                            Body = body,
                            IsHtml = true
                        });
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException("Business operation aborted: The rejection email could not be sent. Please check the SMTP configuration or network connection.", ex);
                    }
                }

                // Calculate stats before transaction completes
                var allRequests = await _repository.GetAllAsync();
                var stats = new LicenseRequestStatsDto
                {
                    TotalRequests = allRequests.Count(),
                    PendingRequests = allRequests.Count(r => r.RequestStatus == "Pending"),
                    ApprovedRequests = allRequests.Count(r => r.RequestStatus == "Approved"),
                    RejectedRequests = allRequests.Count(r => r.RequestStatus == "Rejected")
                };

                var notificationPayload = new LicenseRequestStatusChangedDto
                {
                    RequestId = request.LicenseRequestId,
                    NewStatus = "Rejected",
                    PendingCount = stats.PendingRequests,
                    Stats = stats,
                    Timestamp = DateTime.UtcNow
                };

                scope.Complete();
                scope.Dispose(); // Manually end the transaction scope before broadcasting

                // Transaction is committed. Safe to broadcast SignalR.
                _ = Task.Run(async () =>
                {
                    try { await _notificationService.NotifyLicenseRequestStatusChangedAsync(notificationPayload); }
                    catch (Exception ex) { Console.Error.WriteLine($"[SignalR] Failed to broadcast LicenseRequestStatusChanged (Rejected): {ex.Message}"); }
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("The license request status was already changed by another user.");
            }
        }

        public async Task<LicenseRequestStatsDto> GetStatsAsync()
        {
            var requests = await _repository.GetAllAsync();
            return new LicenseRequestStatsDto
            {
                TotalRequests = requests.Count(),
                PendingRequests = requests.Count(r => r.RequestStatus == "Pending"),
                ApprovedRequests = requests.Count(r => r.RequestStatus == "Approved"),
                RejectedRequests = requests.Count(r => r.RequestStatus == "Rejected")
            };
        }

        public async Task<int> GetPendingCountAsync()
        {
            return await _repository.GetPendingCountAsync();
        }

        public async Task<IEnumerable<LicenseRequestEventDto>> GetEventsAsync(long id)
        {
            var events = await _requestEventRepo.GetAllAsync();
            return events.Where(e => e.LicenseRequestId == id).Select(e => new LicenseRequestEventDto
            {
                EventId = e.EventId,
                EventDate = e.EventDate,
                EventType = e.EventType,
                OldStatus = e.OldStatus,
                NewStatus = e.NewStatus,
                Actor = e.Actor,
                ActorRole = e.ActorRole,
                Notes = e.Notes
            }).OrderByDescending(e => e.EventDate);
        }

        private string GenerateRequestCode()
        {
            return $"REQ-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";
        }

        private async Task SendActivationEmail(Client client, Product? product, string activationKey)
        {
            if (string.IsNullOrWhiteSpace(client.Email)) return;

            var body = $@"
                <h2>Your License Request has been Approved</h2>
                <p>Dear {client.ClientName},</p>
                <p>Your license request for <strong>{product?.ProductName ?? "your product"}</strong> has been approved.</p>
                <p>Your Activation Key is: <strong>{activationKey}</strong></p>
                <p>Please use this key within the application to bind your license and retrieve your .lic file.</p>
                <br/>
                <p>Thank you.</p>
            ";

            await _mailService.SendEmailAsync(new EmailMessage
            {
                To = client.Email,
                Subject = "License Request Approved",
                Body = body,
                IsHtml = true
            });
        }
    }
}


