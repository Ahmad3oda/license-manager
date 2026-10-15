using System;

namespace LicenseManagerBackend.Application.BackgroundServices
{
    public class TokenRevocationMessage
    {
        public Guid? UserId { get; set; }
        public Guid? RoleId { get; set; }
    }
}
