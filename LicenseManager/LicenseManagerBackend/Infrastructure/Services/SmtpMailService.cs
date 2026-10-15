using System;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Configuration;
using LicenseManagerBackend.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

using LicenseManagerBackend.Domain.Entities;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace LicenseManagerBackend.Infrastructure.Services
{
    public class SmtpMailService : IMailService
    {
        private readonly ILogger<SmtpMailService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SmtpMailService(IServiceProvider serviceProvider, ILogger<SmtpMailService> logger, IHttpContextAccessor httpContextAccessor)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        private MimeMessage CreateMimeMessage(string to, string subject, string body, bool isHtml, SmtpSettingsDto settings)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("License Manager", settings.SenderEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
            {
                bodyBuilder.HtmlBody = body;
            }
            else
            {
                bodyBuilder.TextBody = body;
            }

            message.Body = bodyBuilder.ToMessageBody();
            return message;
        }

        private async Task<SmtpClient> GetConnectedClientAsync(SmtpSettingsDto settings)
        {
            var client = new SmtpClient();
            var secureSocketOption = settings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
            await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, secureSocketOption);

            if (!string.IsNullOrEmpty(settings.Username) && !string.IsNullOrEmpty(settings.SenderPassword))
            {
                await client.AuthenticateAsync(settings.Username, settings.SenderPassword);
            }

            return client;
        }

        public Task<SmtpSettingsDto?> GetSmtpSettingsAsync()
        {
            SmtpSettingsDto? result = null;
            var config = _serviceProvider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            var globalSmtp = config.GetSection("SmtpSettings");
            
            if (globalSmtp.Exists())
            {
                result = new SmtpSettingsDto
                {
                    SmtpHost = globalSmtp["SmtpHost"] ?? "",
                    SmtpPort = int.TryParse(globalSmtp["SmtpPort"], out int port) ? port : 0,
                    EnableSsl = bool.TryParse(globalSmtp["EnableSsl"], out bool ssl) ? ssl : false,
                    Username = globalSmtp["Username"] ?? "",
                    SenderEmail = globalSmtp["SenderEmail"] ?? "",
                    SenderPassword = globalSmtp["SenderPassword"] ?? ""
                };
            }

            return Task.FromResult(result);
        }
        public async Task UpdateSmtpSettingsAsync(UpdateSmtpSettingsDto request)
        {
            var configPath = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "appsettings.json");
            var json = await System.IO.File.ReadAllTextAsync(configPath);
            var jNode = System.Text.Json.Nodes.JsonNode.Parse(json) as System.Text.Json.Nodes.JsonObject;
            
            if (jNode != null)
            {
                var smtpNode = new System.Text.Json.Nodes.JsonObject
                {
                    ["SmtpHost"] = request.SmtpHost,
                    ["SmtpPort"] = request.SmtpPort,
                    ["EnableSsl"] = request.EnableSsl,
                    ["Username"] = request.Username,
                    ["SenderEmail"] = request.SenderEmail,
                    ["SenderPassword"] = request.SenderPassword
                };
                
                jNode["SmtpSettings"] = smtpNode;

                var options = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                await System.IO.File.WriteAllTextAsync(configPath, jNode.ToJsonString(options));
            }
        }

        public async Task ValidateSmtpConfigurationAsync()
        {
            var settings = await GetSmtpSettingsAsync();
            if (settings == null || 
                string.IsNullOrWhiteSpace(settings.SmtpHost) || 
                string.IsNullOrWhiteSpace(settings.Username) || 
                string.IsNullOrWhiteSpace(settings.SenderEmail) || 
                string.IsNullOrWhiteSpace(settings.SenderPassword) || 
                settings.SmtpPort <= 0)
            {
                throw new InvalidOperationException("SMTP configuration is missing or incomplete. Please configure SMTP settings before performing this operation.");
            }
        }

        public async Task SendEmailAsync(EmailMessage email)
        {
            try
            {
                await ValidateSmtpConfigurationAsync();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "The recipient email '{Recipient}' is valid, but the SMTP configuration is invalid or missing.", email.To);
                throw new Exception($"Cannot send email to {email.To} because SMTP configuration is invalid or missing.", ex);
            }

            var settings = await GetSmtpSettingsAsync();
            if (settings == null) throw new Exception("SMTP Settings are not configured.");

            try
            {
                var message = CreateMimeMessage(email.To, email.Subject, email.Body, email.IsHtml, settings);

                using var client = await GetConnectedClientAsync(settings);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent successfully | Recipient: {Recipient} | Subject: {Subject} | Timestamp: {Timestamp}", email.To, email.Subject, DateTime.UtcNow);
            }
            catch (MailKit.Security.AuthenticationException authEx)
            {
                _logger.LogError(authEx, "SMTP Authentication failed. The configured credentials are invalid or not accepted by the server. | Recipient: {Recipient}", email.To);
                throw new Exception("SMTP Authentication failed. Please check the configured Username and Password.", authEx);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email | Recipient: {Recipient} | Subject: {Subject} | Timestamp: {Timestamp}", email.To, email.Subject, DateTime.UtcNow);
                throw new Exception($"Failed to send email to {email.To}. See inner exception for details.", ex);
            }
        }

        public async Task SendBulkEmailAsync(BulkEmailMessage email)
        {
            if (email.Recipients == null || email.Recipients.Count == 0) return;

            var settings = await GetSmtpSettingsAsync();
            if (settings == null) throw new Exception("SMTP Settings are not configured.");

            using var client = new SmtpClient();
            try
            {
                var secureSocketOption = settings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
                await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, secureSocketOption);

                if (!string.IsNullOrEmpty(settings.Username) && !string.IsNullOrEmpty(settings.SenderPassword))
                {
                    await client.AuthenticateAsync(settings.Username, settings.SenderPassword);
                }

                foreach (var recipient in email.Recipients)
                {
                    try
                    {
                        var message = CreateMimeMessage(recipient, email.Subject, email.Body, email.IsHtml, settings);
                        await client.SendAsync(message);
                        _logger.LogInformation("Email sent successfully | Recipient: {Recipient} | Subject: {Subject} | Timestamp: {Timestamp}", recipient, email.Subject, DateTime.UtcNow);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send email | Recipient: {Recipient} | Subject: {Subject} | Timestamp: {Timestamp}", recipient, email.Subject, DateTime.UtcNow);
                    }
                }

                await client.DisconnectAsync(true);
            }
            catch (MailKit.Security.AuthenticationException authEx)
            {
                _logger.LogError(authEx, "Failed to authenticate during bulk send due to invalid SMTP credentials | Timestamp: {Timestamp}", DateTime.UtcNow);
                throw new Exception("SMTP Authentication failed. Please check the configured Username and Password.", authEx);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to establish SMTP connection or authenticate during bulk send | Timestamp: {Timestamp}", DateTime.UtcNow);
                throw new Exception("Failed to send bulk emails due to connection or authentication issues.", ex);
            }
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                var settings = await GetSmtpSettingsAsync();
                if (settings == null) throw new Exception("SMTP Settings are not configured.");

                using var client = await GetConnectedClientAsync(settings);
                await client.DisconnectAsync(true);
                return true;
            }
            catch (MailKit.Security.AuthenticationException authEx)
            {
                _logger.LogError(authEx, "SMTP Authentication failed during connection test. The configured credentials are invalid or rejected.");
                throw new Exception("SMTP Authentication failed. Please check the configured Username and Password.", authEx);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to test SMTP connection | Timestamp: {Timestamp}", DateTime.UtcNow);
                return false;
            }
        }
    }
}

