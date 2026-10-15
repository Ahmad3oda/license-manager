using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.RateLimiting;

namespace LicenseManagerBackend.Controllers
{
    /// <summary>
    /// Handles user authentication, token generation, and password resets.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Authentication")]
    [AllowAnonymous]
    [EnableRateLimiting("LimitPolicy")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly AuthCookieSettings _cookieSettings;

        public AuthController(IAuthService authService, Microsoft.Extensions.Options.IOptions<AuthCookieSettings> cookieSettings)
        {
            _authService = authService;
            _cookieSettings = cookieSettings.Value;
        }

        /// <summary>
        /// Authenticates a user and returns a JWT token.
        /// </summary>
        /// <param name="request">The login credentials.</param>
        /// <response code="200">Returns the JWT access token.</response>
        /// <response code="401">If the credentials are invalid.</response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            try
            {
                var (accessToken, refreshToken) = await _authService.LoginAsync(request);
                SetRefreshTokenCookie(refreshToken);
                return Ok(new AuthResponseDto(accessToken));
            }
            catch (Exception ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Refreshes the JWT token using the refresh token cookie.
        /// </summary>
        /// <response code="200">Returns the new JWT access token.</response>
        /// <response code="401">If the refresh token is missing or invalid.</response>
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Refresh()
        {
            try
            {
                var refreshToken = Request.Cookies["refreshToken"];
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return Unauthorized(new { message = "Refresh token is missing." });
                }

                var (newAccessToken, newRefreshToken) = await _authService.RefreshTokenAsync(refreshToken);
                SetRefreshTokenCookie(newRefreshToken);
                return Ok(new AuthResponseDto(newAccessToken));
            }
            catch (Exception ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Logs out the user and invalidates their refresh token.
        /// </summary>
        /// <response code="200">Successfully logged out.</response>
        /// <response code="400">If there was an error during logout.</response>
        [HttpPost("logout")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var refreshToken = Request.Cookies["refreshToken"];
                if (!string.IsNullOrEmpty(refreshToken))
                {
                    await _authService.LogoutAsync(refreshToken);
                }

                Response.Cookies.Delete("refreshToken");
                return Ok(new { message = "Logged out successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Initiates a password reset process by sending an email.
        /// </summary>
        /// <param name="request">The user's email address.</param>
        /// <response code="200">Confirmation that the link was sent (if the email exists).</response>
        [HttpPost("forgot-password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request)
        {
            try
            {
                await _authService.ForgotPasswordAsync(request.Email);
                return Ok(new { message = "If the email exists, a reset link has been sent." });
            }
            catch (Exception)
            {
                // In production, we might want to log this error
                return Ok(new { message = "If the email exists, a reset link has been sent." });
            }
        }

        /// <summary>
        /// Validates a password reset token.
        /// </summary>
        /// <param name="request">The reset token.</param>
        /// <response code="200">If the token is valid.</response>
        /// <response code="400">If the token is invalid or expired.</response>
        [HttpPost("validate-reset-token")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ValidateResetToken([FromBody] ValidateResetTokenRequestDto request)
        {
            try
            {
                await _authService.ValidateResetTokenAsync(request.Token);
                return Ok(new { message = "Token is valid." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Resets a user's password using a valid token.
        /// </summary>
        /// <param name="request">The reset token and new password.</param>
        /// <response code="200">Successfully reset password.</response>
        /// <response code="400">If the token is invalid or expired.</response>
        [HttpPost("reset-password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request)
        {
            try
            {
                await _authService.ResetPasswordAsync(request.Token, request.NewPassword);
                return Ok(new { message = "Password reset successfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private void SetRefreshTokenCookie(string token)
        {
            var sameSite = SameSiteMode.Strict;
            if (Enum.TryParse<SameSiteMode>(_cookieSettings.SameSite, true, out var parsedSameSite))
            {
                sameSite = parsedSameSite;
            }

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = _cookieSettings.Secure,
                SameSite = sameSite,
                Expires = DateTime.UtcNow.AddDays(30)
            };
            Response.Cookies.Append("refreshToken", token, cookieOptions);
        }
    }
}


