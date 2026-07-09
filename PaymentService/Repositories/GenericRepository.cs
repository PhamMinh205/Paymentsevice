using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using System.Linq.Expressions;

namespace PaymentService.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly PaymentDbContext Db;
        protected readonly DbSet<T> DbSet;

        public GenericRepository(PaymentDbContext db)
        {
            Db = db;
            DbSet = db.Set<T>();
        }

        public virtual async Task<T?> GetByIdAsync(int id) => await DbSet.FindAsync(id);

        public virtual async Task<List<T>> GetAllAsync() => await DbSet.ToListAsync();

        public virtual async Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) => await DbSet.Where(predicate).ToListAsync();

        public virtual async Task AddAsync(T entity) => await DbSet.AddAsync(entity);

        public virtual void Update(T entity) => DbSet.Update(entity);

        public virtual void Delete(T entity) => DbSet.Remove(entity);

        public Task<int> SaveChangesAsync() => Db.SaveChangesAsync();
    }
}
