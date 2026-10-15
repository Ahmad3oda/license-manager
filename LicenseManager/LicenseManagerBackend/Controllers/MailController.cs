using System;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LicenseManagerBackend.Application.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Manages SMTP configuration and email testing functionality.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Mail Configuration")]
    public class MailController : ControllerBase
    {
        private readonly IMailService _mailService;

        public MailController(IMailService mailService)
        {
            _mailService = mailService;
        }

        /// <summary>
        /// Gets the current SMTP configuration settings.
        /// </summary>
        /// <response code="200">Returns the SMTP settings, or null if unconfigured.</response>
        [HttpGet("smtp")]
        [HasPermission("SMTPSettings.View")]
        [ProducesResponseType(typeof(SmtpSettingsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSmtpSettings()
        {
            var settings = await _mailService.GetSmtpSettingsAsync();
            return Ok(settings); // Return 200 even if null, so frontend knows it's unconfigured
        }

        /// <summary>
        /// Updates the SMTP configuration settings.
        /// </summary>
        /// <param name="request">The new SMTP settings.</param>
        /// <response code="200">Successfully updated SMTP settings.</response>
        /// <response code="401">If the user is not authenticated properly.</response>
        [HttpPut("smtp")]
        [HasPermission("SMTPSettings.Edit")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> UpdateSmtpSettings([FromBody] UpdateSmtpSettingsDto request)
        {
            await _mailService.UpdateSmtpSettingsAsync(request);
            return Ok(new { message = "SMTP settings updated successfully." });
        }

        /// <summary>
        /// Tests the current SMTP connection and optionally sends a test email.
        /// </summary>
        /// <param name="request">The email address to send the test message to.</param>
        /// <response code="200">SMTP test was successful.</response>
        /// <response code="400">If the email is missing or test failed.</response>
        [HttpPost("test")]
        [EnableRateLimiting("LimitPolicy")]
        [HasPermission("SMTPSettings.TestEmail")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> TestConnection([FromBody] TestEmailRequest request)
        {
            if (string.IsNullOrEmpty(request.Email))
            {
                return BadRequest(new { message = "Email address is required." });
            }

            try
            {
                var isConnected = await _mailService.TestConnectionAsync();
                if (!isConnected)
                {
                    return BadRequest(new { message = "Failed to connect to SMTP server. Check configuration and logs." });
                }

                var emailMessage = new EmailMessage
                {
                    To = request.Email,
                    Subject = "License Manager - SMTP Test",
                    Body = "<h2>SMTP Test Successful</h2><p>This email confirms that the configured SMTP server is working correctly.</p>",
                    IsHtml = true
                };

                await _mailService.SendEmailAsync(emailMessage);

                return Ok(new { message = "SMTP configuration is valid and test email sent successfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}


