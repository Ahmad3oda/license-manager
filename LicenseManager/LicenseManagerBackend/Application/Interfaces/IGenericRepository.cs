using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(object id);
        Task<IEnumerable<T>> GetAllAsync();
        Task AddAsync(T entity);
        Task<T?> FirstOrDefaultAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate);
        Task<IEnumerable<T>> FindAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate);
        void Update(T entity);
        void Delete(T entity);
        Task SaveChangesAsync();
    }
}
