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
    public class TokenRevocationBackgroundService : BackgroundService
    {
        private readonly TokenRevocationChannel _channel;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<TokenRevocationBackgroundService> _logger;

        public TokenRevocationBackgroundService(
            TokenRevocationChannel channel,
            IServiceScopeFactory serviceScopeFactory,
            ILogger<TokenRevocationBackgroundService> logger)
        {
            _channel = channel;
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Token Revocation Background Service is starting.");

            await foreach (var message in _channel.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await ProcessRevocationAsync(message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred processing token revocation message.");
                }
            }

            _logger.LogInformation("Token Revocation Background Service is stopping.");
        }

        private async Task ProcessRevocationAsync(TokenRevocationMessage message)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var refreshTokenRepository = scope.ServiceProvider.GetRequiredService<IGenericRepository<RefreshToken>>();
            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            if (message.UserId.HasValue)
            {
                _logger.LogInformation("Revoking tokens for User ID: {UserId}", message.UserId.Value);
                var tokens = await refreshTokenRepository.FindAsync(rt => rt.UserId == message.UserId.Value);
                foreach (var token in tokens)
                {
                    refreshTokenRepository.Delete(token);
                }
                await refreshTokenRepository.SaveChangesAsync();
            }
            else if (message.RoleId.HasValue)
            {
                _logger.LogInformation("Revoking tokens for all users with Role ID: {RoleId}", message.RoleId.Value);
                var users = await userRepository.FindAsync(u => u.RoleId == message.RoleId.Value);
                var userIds = users.Select(u => u.Id).ToList();

                if (userIds.Any())
                {
                    var tokens = await refreshTokenRepository.FindAsync(rt => userIds.Contains(rt.UserId));
                    foreach (var token in tokens)
                    {
                        refreshTokenRepository.Delete(token);
                    }
                    await refreshTokenRepository.SaveChangesAsync();
                }
            }
        }
    }
}
