using System.Collections.Generic;
using System.Threading.Tasks;
using LicenseManagerBackend.Domain.Entities;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicenseRepository : IGenericRepository<IssuedLicense>
    {
        Task<(IEnumerable<IssuedLicense> Items, int TotalCount)> GetPagedAsync(LicensePagedRequest request);
        Task<IssuedLicense?> GetByActivationKeyAsync(string activationKey);
        Task<IssuedLicense?> GetByIdWithDetailsAsync(long id);
    }
}

