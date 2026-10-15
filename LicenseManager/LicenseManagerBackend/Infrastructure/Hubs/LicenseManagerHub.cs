using System;
using System.Security.Claims;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LicenseManagerBackend.Infrastructure.Hubs
{
    [Authorize]
    public class LicenseManagerHub : Hub
    {
        private readonly IPermissionAuthorizationService _permissionService;
        private const string LicenseRequestViewersGroup = "LicenseRequestViewers";

        public LicenseManagerHub(IPermissionAuthorizationService permissionService)
        {
            _permissionService = permissionService;
        }

        public override async Task OnConnectedAsync()
        {
            var userIdStr = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) 
                         ?? Context.User?.FindFirstValue("sub");

            Console.WriteLine($"[SignalR] Client Connected: ConnectionId = {Context.ConnectionId}, UserId = {userIdStr}");

            if (Guid.TryParse(userIdStr, out var userId))
            {
                var hasPermission = await _permissionService.HasPermissionAsync(userId, "LicenseRequests.View");
                Console.WriteLine($"[SignalR] Permission Check: User = {userId}, HasPermission = {hasPermission}");
                if (hasPermission)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, LicenseRequestViewersGroup);
                    Console.WriteLine($"[SignalR] User added to group: {LicenseRequestViewersGroup}");
                }
            }
            else
            {
                Console.WriteLine($"[SignalR] Warning: Could not parse User ID. IsAuthenticated = {Context.User?.Identity?.IsAuthenticated}");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"[SignalR] Client Disconnected: ConnectionId = {Context.ConnectionId}");
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, LicenseRequestViewersGroup);
            await base.OnDisconnectedAsync(exception);
        }
    }
}
