using System.ComponentModel.DataAnnotations;
using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details to create a user.</summary>
    /// <param name="Email">User's email. <example>jdoe@licensemanager.com</example></param>
    /// <param name="Password">User's password. <example>SecretPassword!123</example></param>
    /// <param name="RoleCode">Role code to assign. <example>Support</example></param>
    public record CreateUserRequestDto(
        [Required][EmailAddress][StringLength(255, ErrorMessage = "Email cannot exceed 255 characters.")][RegularExpression(@"^[^<>]+$", ErrorMessage = "Email cannot contain HTML tags.")] string Email, 
        [Required][StringLength(100, ErrorMessage = "Password cannot exceed 100 characters.")][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Password cannot be empty or whitespace.")] string Password, 
        [Required][StringLength(50, ErrorMessage = "Role cannot exceed 50 characters.")][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Role cannot be empty or whitespace.")] string RoleCode);
    
    /// <summary>Details to update a user.</summary>
    /// <param name="Email">User's email. <example>jdoe@licensemanager.com</example></param>
    /// <param name="Password">Optional new password. <example>NewPassword!123</example></param>
    /// <param name="RoleCode">Role code to assign. <example>Admin</example></param>
    public record UpdateUserRequestDto(
        [Required][EmailAddress][StringLength(255, ErrorMessage = "Email cannot exceed 255 characters.")][RegularExpression(@"^[^<>]+$", ErrorMessage = "Email cannot contain HTML tags.")] string Email, 
        [StringLength(100, ErrorMessage = "Password cannot exceed 100 characters.")] string? Password, 
        [Required][StringLength(50, ErrorMessage = "Role cannot exceed 50 characters.")][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Role cannot be empty or whitespace.")] string RoleCode);
    
    /// <summary>Standard user response object.</summary>
    public record UserResponseDto(Guid Id, string Email, string RoleCode, string RoleName, DateTime CreatedAt, DateTime UpdatedAt, bool IsDeleted);

}

