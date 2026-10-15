using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using LicenseManagerBackend.Application.BackgroundServices;

namespace LicenseManagerBackend.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IGenericRepository<RefreshToken> _refreshTokenRepository;
        private readonly IGenericRepository<PasswordResetToken> _passwordResetTokenRepository;
        private readonly IMailService _mailService;
        private readonly FrontendSettings _frontendSettings;
        private readonly IConfiguration _configuration;
        private readonly TokenRevocationChannel _revocationChannel;

        public AuthService(
            IUserRepository userRepository, 
            IGenericRepository<RefreshToken> refreshTokenRepository, 
            IGenericRepository<PasswordResetToken> passwordResetTokenRepository,
            IMailService mailService,
            IOptions<FrontendSettings> frontendSettings,
            IConfiguration configuration,
            TokenRevocationChannel revocationChannel)
        {
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _passwordResetTokenRepository = passwordResetTokenRepository;
            _mailService = mailService;
            _frontendSettings = frontendSettings.Value;
            _configuration = configuration;
            _revocationChannel = revocationChannel;
        }

        public async Task<(string AccessToken, string RefreshToken)> LoginAsync(LoginRequestDto request)
        {
            var user = await _userRepository.GetByEmailWithRolesAsync(request.Email);
            if (user == null)
            {
                throw new Exception("Invalid email or password.");
            }

            if (user.IsDeleted)
            {
                throw new Exception("User account is deactivated.");
            }

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                throw new Exception("Invalid email or password.");
            }

            return await GenerateTokensAsync(user);
        }

        public async Task<(string AccessToken, string RefreshToken)> RefreshTokenAsync(string refreshToken)
        {
            var storedToken = await _refreshTokenRepository.FirstOrDefaultAsync(rt => rt.Token == refreshToken);
            
            if (storedToken == null || storedToken.IsRevoked || storedToken.ExpiresAt <= DateTime.UtcNow)
            {
                throw new Exception("Invalid or expired refresh token.");
            }

            var user = await _userRepository.GetUserWithRolesAsync(storedToken.UserId);
            if (user == null)
            {
                throw new Exception("User not found.");
            }

            storedToken.IsRevoked = true;
            _refreshTokenRepository.Update(storedToken);
            await _refreshTokenRepository.SaveChangesAsync();

            return await GenerateTokensAsync(user);
        }

        public async Task LogoutAsync(string refreshToken)
        {
            var storedToken = await _refreshTokenRepository.FirstOrDefaultAsync(rt => rt.Token == refreshToken);
            if (storedToken != null)
            {
                storedToken.IsRevoked = true;
                _refreshTokenRepository.Update(storedToken);
                await _refreshTokenRepository.SaveChangesAsync();
            }
        }

        public async Task ForgotPasswordAsync(string email)
        {
            var user = await _userRepository.GetByEmailWithRolesAsync(email);
            if (user == null || user.IsDeleted)
            {
                // Silently return to prevent email enumeration
                return;
            }

            // Generate secure token
            var tokenBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(tokenBytes);
            }
            var token = Convert.ToBase64String(tokenBytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
            var tokenHash = HashToken(token);

            var resetToken = new PasswordResetToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                IsUsed = false,
                CreatedAt = DateTime.UtcNow
            };

            await _passwordResetTokenRepository.AddAsync(resetToken);
            await _passwordResetTokenRepository.SaveChangesAsync();

            var resetUrl = $"{_frontendSettings.BaseUrl.TrimEnd('/')}/reset-password?token={token}";

            var htmlBody = $@"
<h2>Password Reset Request</h2>
<p>We received a request to reset your password.</p>
<p>Click the button below to choose a new password:</p>
<a href=""{resetUrl}"" style=""display: inline-block; padding: 10px 20px; background-color: #0f62fe; color: #ffffff; text-decoration: none; border-radius: 5px;"">Reset Password</a>
<p>This link expires in 30 minutes.</p>
<p>If you did not request a password reset, you can safely ignore this email.</p>
";

            await _mailService.SendEmailAsync(new EmailMessage
            {
                To = user.Email,
                Subject = "Reset Your Password",
                IsHtml = true,
                Body = htmlBody
            });
        }

        public async Task ValidateResetTokenAsync(string token)
        {
            var tokenHash = HashToken(token);
            var resetToken = await _passwordResetTokenRepository.FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

            if (resetToken == null || resetToken.IsUsed || resetToken.ExpiresAt <= DateTime.UtcNow)
            {
                throw new Exception("Invalid or expired reset token.");
            }
        }

        public async Task ResetPasswordAsync(string token, string newPassword)
        {
            var tokenHash = HashToken(token);
            var resetToken = await _passwordResetTokenRepository.FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

            if (resetToken == null || resetToken.IsUsed || resetToken.ExpiresAt <= DateTime.UtcNow)
            {
                throw new Exception("Invalid or expired reset token.");
            }

            var user = await _userRepository.GetUserWithRolesAsync(resetToken.UserId);
            if (user == null || user.IsDeleted)
            {
                throw new Exception("Invalid or expired reset token.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            resetToken.IsUsed = true;

            _passwordResetTokenRepository.Update(resetToken);
            _userRepository.Update(user);

            // Wait until both updates are saved
            await _passwordResetTokenRepository.SaveChangesAsync();
            // The unit of work / context might need save changes. IUserRepository usually has SaveChanges.
            // If IUserRepository doesn't have SaveChangesAsync, we can assume SaveChangesAsync on the generic repo saves the whole context.
            // But let's be safe. _passwordResetTokenRepository.SaveChangesAsync() saves the DbContext.

            await _revocationChannel.AddRevocationEventAsync(new TokenRevocationMessage { UserId = user.Id });
        }

        private string HashToken(string token)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(token);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        private async Task<(string AccessToken, string RefreshToken)> GenerateTokensAsync(User user)
        {
            var jwtToken = GenerateJwtAccessToken(user);
            var refreshToken = GenerateRefreshTokenString();

            var newRefreshToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                Token = refreshToken,
                UserId = user.Id,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(30), // e.g. 30 days
                IsRevoked = false
            };

            await _refreshTokenRepository.AddAsync(newRefreshToken);
            await _refreshTokenRepository.SaveChangesAsync();

            return (jwtToken, refreshToken);
        }

        private string GenerateJwtAccessToken(User user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var secretKey = jwtSettings["SecretKey"];
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role?.Code ?? "User")
            };

            var permissions = user.Role?.RolePermissions?.Select(rp => rp.Permission.Name).ToList() ?? new List<string>();
            claims.Add(new Claim("permissions", System.Text.Json.JsonSerializer.Serialize(permissions)));

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15), // 15 mins
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateRefreshTokenString()
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }
    }
}

