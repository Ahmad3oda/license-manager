using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LicenseManagerBackend.Application.DTOs
{

    public class AuthCookieSettings
    {
        public bool Secure { get; set; } = true;
        public string SameSite { get; set; } = "Strict";
    }


    public class FrontendSettings
    {
        public string BaseUrl { get; set; } = string.Empty;
    }


    /// <summary>Details of a single email message.</summary>
    public class EmailMessage
    {
        [Required]
        [EmailAddress]
        public string To { get; set; } = string.Empty;
        
        [Required]
        public string Subject { get; set; } = string.Empty;
        
        [Required]
        public string Body { get; set; } = string.Empty;
        
        public bool IsHtml { get; set; } = true;
    }

    /// <summary>Details of a bulk email message sent to multiple recipients.</summary>
    public class BulkEmailMessage
    {
        [Required]
        public List<string> Recipients { get; set; } = new List<string>();
        
        [Required]
        public string Subject { get; set; } = string.Empty;
        
        [Required]
        public string Body { get; set; } = string.Empty;
        
        public bool IsHtml { get; set; } = true;
    }

    /// <summary>Data for sending a test email.</summary>
    public class TestEmailRequest
    {
        /// <example>admin@licensemanager.com</example>
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>SMTP configuration settings.</summary>
    public class SmtpSettingsDto
    {
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public bool EnableSsl { get; set; }
        public string Username { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        // Expose password only if explicitly requested, but for settings GET we shouldn't expose it or mask it
        public string SenderPassword { get; set; } = string.Empty;
    }

    /// <summary>Data for updating SMTP configuration settings.</summary>
    public class UpdateSmtpSettingsDto
    {
        /// <example>smtp.example.com</example>
        [Required]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "SMTP Host cannot be empty or whitespace.")]
        public string SmtpHost { get; set; } = string.Empty;
        
        /// <example>587</example>
        [Required]
        public int SmtpPort { get; set; }
        
        /// <example>true</example>
        public bool EnableSsl { get; set; }
        
        /// <example>smtp_user</example>
        [Required]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Username cannot be empty or whitespace.")]
        public string Username { get; set; } = string.Empty;
        
        /// <example>noreply@licensemanager.com</example>
        [Required]
        [EmailAddress]
        [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Sender Email cannot be empty or whitespace.")]
        public string SenderEmail { get; set; } = string.Empty;
        
        /// <example>SecurePassword!123</example>
        public string SenderPassword { get; set; } = string.Empty;
    }

}

