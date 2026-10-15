using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LicenseManagerBackend.Application.BackgroundServices
{
    public class ExpiredTokensCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<ExpiredTokensCleanupService> _logger;

        public ExpiredTokensCleanupService(IServiceScopeFactory serviceScopeFactory, ILogger<ExpiredTokensCleanupService> logger)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Expired Tokens Cleanup Service is starting.");

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await CleanupExpiredTokensAsync();
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Expired Tokens Cleanup Service is stopping.");
            }
        }

        private async Task CleanupExpiredTokensAsync()
        {
            try
            {
                _logger.LogInformation("Running expired tokens cleanup job...");

                using var scope = _serviceScopeFactory.CreateScope();
                var refreshTokenRepository = scope.ServiceProvider.GetRequiredService<IGenericRepository<RefreshToken>>();

                var expiredTokens = await refreshTokenRepository.FindAsync(rt => rt.ExpiresAt < DateTime.UtcNow);
                var toDelete = expiredTokens.ToList();

                if (toDelete.Any())
                {
                    foreach (var token in toDelete)
                    {
                        refreshTokenRepository.Delete(token);
                    }
                    await refreshTokenRepository.SaveChangesAsync();
                    _logger.LogInformation("Successfully deleted {Count} expired refresh token(s).", toDelete.Count);
                }
                else
                {
                    _logger.LogInformation("No expired refresh tokens found.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while cleaning up expired tokens.");
            }
        }
    }
}
