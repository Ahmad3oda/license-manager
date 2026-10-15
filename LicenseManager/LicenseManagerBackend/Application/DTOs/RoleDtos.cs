using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Details to create a role.</summary>
    /// <param name="Name">The display name of the role. <example>Support Specialist</example></param>
    /// <param name="Code">A unique identifier code. <example>Support</example></param>
    /// <param name="Description">An optional description. <example>Customer support role with basic permissions.</example></param>
    public record CreateRoleRequestDto(
        [Required][StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Name cannot be empty or whitespace.")] string Name, 
        [Required][StringLength(50, ErrorMessage = "Code cannot exceed 50 characters.")][RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Code cannot be empty or whitespace.")] string Code, 
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")] string? Description);
    
    /// <summary>Details to update a role.</summary>
    /// <param name="Description">An optional description. <example>Customer support role with extended permissions.</example></param>
    /// <param name="Permissions">List of permission GUIDs. <example>["3fa85f64-5717-4562-b3fc-2c963f66afa6"]</example></param>
    public record UpdateRoleRequestDto(
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")] string Description, 
        IEnumerable<Guid> Permissions);
    
    /// <summary>Standard role response object.</summary>
    public record RoleResponseDto(string Code, string Name, string? Description, int UserCount, IEnumerable<PermissionResponseDto> Permissions);

}

