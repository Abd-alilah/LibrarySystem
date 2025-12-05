using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.DAL.Repositories.Generic
{
        public interface IRepository<TEntity> where TEntity : class
        {
            Task<IEnumerable<TEntity>> GetAllAsync();
            Task<TEntity?> GetByIdAsync(int id);
            Task AddAsync(TEntity entity);
            void Update(TEntity entity);
            Task DeleteAsync(int id);
            Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate);
            Task SaveChangesAsync();
            Task<IEnumerable<TEntity>> GetAllWithIncludesAsync(params string[] includes);

    }
}
