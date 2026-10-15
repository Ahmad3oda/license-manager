using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>Standard permission response object.</summary>
    public record PermissionResponseDto(Guid Id, string Name, string? Description);

}

