using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Services
{
    public class LicenseExpirationService : BackgroundService
    {
        private readonly ILogger<LicenseExpirationService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);

        public LicenseExpirationService(ILogger<LicenseExpirationService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("License Expiration Service is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndRevokeExpiredLicensesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing License Expiration Service.");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("License Expiration Service is stopping.");
        }

        private async Task CheckAndRevokeExpiredLicensesAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var licenseRepo = scope.ServiceProvider.GetRequiredService<ILicenseRepository>();
            var licenseEventRepo = scope.ServiceProvider.GetRequiredService<IGenericRepository<LicenseEvent>>();
            var mailService = scope.ServiceProvider.GetRequiredService<IMailService>();

            var allLicenses = await licenseRepo.GetAllAsync();
            
            var expiredLicenses = allLicenses.Where(l => 
                (l.Status == "Running" || l.Status == "Pending") && 
                l.ExpiryDate.HasValue && 
                l.ExpiryDate.Value <= DateTime.UtcNow).ToList();

            if (!expiredLicenses.Any()) return;

            foreach (var license in expiredLicenses)
            {
                var oldStatus = license.Status;
                license.Status = "Expired";
                
                licenseRepo.Update(license);

                await licenseEventRepo.AddAsync(new LicenseEvent
                {
                    IssuedLicenseId = license.IssuedLicenseId,
                    EventDate = DateTime.UtcNow,
                    EventType = "License Expired",
                    OldStatus = oldStatus,
                    NewStatus = "Expired",
                    Actor = "system",
                    ActorRole = "System",
                    Notes = "License automatically expired because the expiration date was reached."
                });

                if (license.Client != null && !string.IsNullOrWhiteSpace(license.Client.Email))
                {
                    try
                    {
                        var subject = $"License Expired: {license.ActivationKey}";
                        var body = $@"
                        <div style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>Your License Has Expired</h2>
                            <p>Hello {license.Client.ClientName},</p>
                            <p>This is an automated notification that your license <strong>{license.ActivationKey}</strong> for product <strong>{license.SerialNumber?.Product?.ProductName}</strong> has expired.</p>
                            <p>To reactivate your license, please contact your administrator to renew your contract.</p>
                            <br>
                            <p>Thank you,</p>
                            <p>License Management System</p>
                        </div>";

                        await mailService.SendEmailAsync(new LicenseManagerBackend.Application.DTOs.EmailMessage
                        {
                            To = license.Client.Email,
                            Subject = subject,
                            Body = body,
                            IsHtml = true
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send expiration email to {license.Client.Email}");
                    }
                }
            }

            await licenseRepo.SaveChangesAsync();
            await licenseEventRepo.SaveChangesAsync();
            
            _logger.LogInformation($"Expired {expiredLicenses.Count} licenses.");
        }
    }
}
