using System.Collections.Generic;
using System.Threading.Tasks;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IContractTemplateRepository : IGenericRepository<ContractTemplate>
    {
        Task<(IEnumerable<ContractTemplate> Items, int TotalCount)> GetPagedAsync(ContractTemplatePagedRequest request);
        
    }
}

