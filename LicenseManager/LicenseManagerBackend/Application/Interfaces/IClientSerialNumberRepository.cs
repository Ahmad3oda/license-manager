using System.Threading.Tasks;
using System.Collections.Generic;
using LicenseManagerBackend.Domain.Entities;
using System.Collections.Generic;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IClientSerialNumberRepository : IGenericRepository<ClientSerialNumber>
    {
        new Task<IEnumerable<ClientSerialNumber>> GetAllAsync();
        Task<(IEnumerable<ClientSerialNumber> Items, int TotalCount)> GetPagedAsync(SerialNumberPagedRequest request);
        Task<IEnumerable<ClientSerialNumber>> GetAllWithLicensesAsync();
    }
}

