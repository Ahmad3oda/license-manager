using System.Collections.Generic;
using System;

namespace LicenseManagerBackend.Application.DTOs
{

    /// <summary>
    /// Standardized error response returned by all API endpoints upon failure.
    /// </summary>
    public class ErrorResponseDto
    {
        /// <summary>
        /// Human-readable error message describing the problem.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        // /// <summary>
        // /// The HTTP status code (e.g. 400, 401, 403, 404, 409, 500).
        // /// </summary>
        // public int StatusCode { get; set; }

        // /// <summary>
        // /// Unique trace identifier for debugging and correlating logs.
        // /// </summary>
        // public string? TraceId { get; set; }

        // /// <summary>
        // /// Specific validation errors if the request was malformed.
        // /// </summary>
        // public List<string> Errors { get; set; } = new();
    }


    public class SerialNumberEventDto
    {
        public long EventId { get; set; }
        public DateTime EventDate { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }

    public class LicenseEventDto
    {
        public long EventId { get; set; }
        public DateTime EventDate { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string OldStatus { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }

    public class LicenseRequestEventDto
    {
        public long EventId { get; set; }
        public DateTime EventDate { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string OldStatus { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public string ActorRole { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }


    public class MachineInfo
    {
        public string ProcessorId { get; set; } = string.Empty;
        public string BaseboardId { get; set; } = string.Empty;
    }


    public class PagedRequestDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; }
    }

    public class ClientPagedRequest : PagedRequestDto
    {
        public bool IncludeDeleted { get; set; } = false;
        public string? ActivationStatus { get; set; }
    }

    public class ProductPagedRequest : PagedRequestDto
    {
    }

    public class SerialNumberPagedRequest : PagedRequestDto
    {
        public long? ClientId { get; set; }
        public long? ProductId { get; set; }
        public string? Status { get; set; }
    }

    public class LicenseRequestPagedRequest : PagedRequestDto
    {
        public long? ClientId { get; set; }
        public long? ProductId { get; set; }
        public string? Source { get; set; }
        public string? Status { get; set; }
        public string? Type { get; set; }
    }

    public class UserPagedRequest : PagedRequestDto
    {
        public bool IncludeDeleted { get; set; }
        public string? Role { get; set; }
        public string? ActivationStatus { get; set; }
        /// <summary>Server-side only: set by the controller from the JWT sub claim. Not accepted from query string.</summary>
        public Guid? CurrentUserId { get; set; }
    }

    public class RolePagedRequest : PagedRequestDto
    {
    }

    public class PermissionPagedRequest : PagedRequestDto
    {
    }

    public class ContractTemplatePagedRequest : PagedRequestDto
    {
        public long? ProductId { get; set; }
    }

    public class LicensePagedRequest : PagedRequestDto
    {
        public string? Status { get; set; }
        public long? ClientId { get; set; }
        public long? ProductId { get; set; }
    }


    public class PagedResponseDto<T>
    {
        public IEnumerable<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

}

