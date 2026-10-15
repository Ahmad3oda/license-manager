using System.Threading.Tasks;
using System.Collections.Generic;
using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IClientRepository : IGenericRepository<Client>
    {
        new Task<IEnumerable<Client>> GetAllAsync();
        Task<(IEnumerable<Client> Items, int TotalCount)> GetPagedAsync(ClientPagedRequest request);
        Task<Client?> GetByEmailIncludingDeletedAsync(string email);
        Task<Client?> GetByIdIncludingDeletedAsync(long id);
    }
}

