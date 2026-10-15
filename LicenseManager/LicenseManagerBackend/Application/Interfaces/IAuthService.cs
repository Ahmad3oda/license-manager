using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IAuthService
    {
        Task<(string AccessToken, string RefreshToken)> LoginAsync(LoginRequestDto request);
        Task<(string AccessToken, string RefreshToken)> RefreshTokenAsync(string refreshToken);
        Task LogoutAsync(string refreshToken);

        Task ForgotPasswordAsync(string email);
        Task ValidateResetTokenAsync(string token);
        Task ResetPasswordAsync(string token, string newPassword);
    }
}

