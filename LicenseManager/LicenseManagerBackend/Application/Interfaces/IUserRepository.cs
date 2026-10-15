using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IUserRepository : IGenericRepository<User>
    {
        Task<User?> GetByEmailAsync(string email);
        Task<IEnumerable<User>> GetAllIncludingDeletedAsync();
        Task<User?> GetByIdIncludingDeletedAsync(System.Guid id);
        Task<User?> GetUserWithRolesAsync(System.Guid id);
        Task<User?> GetByEmailWithRolesAsync(string email);
        Task<(IEnumerable<User> Items, int TotalCount)> GetPagedAsync(UserPagedRequest request);
    }
}

