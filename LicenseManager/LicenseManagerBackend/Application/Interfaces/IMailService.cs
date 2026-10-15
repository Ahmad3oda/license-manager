using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IMailService
    {
        Task SendEmailAsync(EmailMessage email);
        Task SendBulkEmailAsync(BulkEmailMessage email);
        Task<bool> TestConnectionAsync();
        Task<SmtpSettingsDto?> GetSmtpSettingsAsync();
        Task UpdateSmtpSettingsAsync(UpdateSmtpSettingsDto request);
        Task ValidateSmtpConfigurationAsync();
    }
}

