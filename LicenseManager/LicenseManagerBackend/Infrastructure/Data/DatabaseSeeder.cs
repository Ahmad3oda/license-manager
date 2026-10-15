using LicenseManagerBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Infrastructure.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            await context.Database.MigrateAsync();

            var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Code == "ADMIN");
            if (adminRole == null)
            {
                adminRole = new Role { Id = Guid.NewGuid(), Name = "Vendor Super Admin", Code = "ADMIN", Description = "Vendor Super Admin" };
                await context.Roles.AddAsync(adminRole);
                await context.SaveChangesAsync();
            }

            var userRole = await context.Roles.FirstOrDefaultAsync(r => r.Code == "USER");
            if (userRole == null)
            {
                userRole = new Role { Id = Guid.NewGuid(), Name = "License Operator", Code = "USER", Description = "License Operator" };
                await context.Roles.AddAsync(userRole);
                await context.SaveChangesAsync();
            }

            var permissionNames = new[]
            {
                "Dashboard.View",
                "Clients.View", "Clients.Create", "Clients.Edit", "Clients.Delete", "Clients.Reactivate",
                "Products.View", "Products.Create", "Products.Edit", "Products.Delete",
                "SerialNumbers.View", "SerialNumbers.ViewEvents",
                "LicenseRequests.View", "LicenseRequests.Approve", "LicenseRequests.Reject", "LicenseRequests.ViewEvents",
                "Licenses.View", "Licenses.EditContract", "Licenses.ChangeStatus", "Licenses.ViewEvents", "Licenses.Download",
                "ContractTemplates.View", "ContractTemplates.Create", "ContractTemplates.Edit",
                "Contracts.View",
                "Users.View", "Users.Create", "Users.Edit", "Users.Delete",
                "Roles.View", "Roles.Create", "Roles.Edit",
                "Permissions.View",
                "SMTPSettings.View", "SMTPSettings.Edit", "SMTPSettings.TestEmail"
            };

            var existingPermissions = await context.Permissions.ToListAsync();
            var existingPermissionNames = existingPermissions.Select(p => p.Name).ToHashSet();

            var newPermissions = new List<Permission>();
            foreach (var name in permissionNames)
            {
                if (!existingPermissionNames.Contains(name))
                {
                    newPermissions.Add(new Permission { Id = Guid.NewGuid(), Name = name, Description = name });
                }
            }

            if (newPermissions.Any())
            {
                await context.Permissions.AddRangeAsync(newPermissions);
                await context.SaveChangesAsync();
            }



            var allPermissions = await context.Permissions.ToListAsync();

            // Clear existing Admin role permissions to ensure we only have the correct ones, or just add missing
            var existingAdminRolePermissions = await context.RolePermissions.Where(rp => rp.RoleId == adminRole.Id).ToListAsync();
            var existingAdminPermissionIds = existingAdminRolePermissions.Select(rp => rp.PermissionId).ToHashSet();

            var newAdminRolePermissions = new List<RolePermission>();
            foreach (var permission in allPermissions)
            {
                if (!existingAdminPermissionIds.Contains(permission.Id))
                {
                    newAdminRolePermissions.Add(new RolePermission { RoleId = adminRole.Id, PermissionId = permission.Id });
                }
            }

            if (newAdminRolePermissions.Any())
            {
                await context.RolePermissions.AddRangeAsync(newAdminRolePermissions);
                await context.SaveChangesAsync();
            }


            if (!await context.Users.AnyAsync(u => u.Email == "ahmed@test.com"))
            {
                var user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = "ahmed@test.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("1234"),
                    RoleId = adminRole.Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await context.Users.AddAsync(user);
            }

            if (!await context.Products.AnyAsync())
            {
                var product = new Product
                {
                    ProductName = "Streamliner V2",
                    ProductCode = "STREAMv2"
                };
                await context.Products.AddAsync(product);
                await context.SaveChangesAsync();
            }

            if (!await context.Clients.AnyAsync())
            {
                var product = await context.Products.FirstAsync();
                var client = new Client
                {
                    ClientName = "Test Client",
                    ClientCode = "CLIENT001",
                    Email = "test@client.com"
                };
                await context.Clients.AddAsync(client);
            }

            await context.SaveChangesAsync();
        }
    }
}
