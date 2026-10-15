using System.ComponentModel.DataAnnotations;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Credentials for authentication.</summary>
    /// <param name="Email">The user's email address.<example>admin@licensemanager.com</example></param>
    /// <param name="Password">The user's password.<example>Admin@123</example></param>
    public record LoginRequestDto(
        [Required][EmailAddress][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Email cannot be empty or whitespace.")] string Email, 
        [Required][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Password cannot be empty or whitespace.")] string Password);
    
    /// <summary>Standard authentication response with access token.</summary>
    public record AuthResponseDto(string AccessToken);


    public class ForgotPasswordRequestDto
    {
        /// <example>admin@licensemanager.com</example>
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }


    public class ResetPasswordRequestDto
    {
        /// <example>valid-reset-token</example>
        [Required]
        public string Token { get; set; } = string.Empty;

        /// <example>NewStrongPassword!123</example>
        [Required]
        [MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;
    }


    public class ValidateResetTokenRequestDto
    {
        /// <example>valid-reset-token</example>
        [Required]
        public string Token { get; set; } = string.Empty;
    }

}
