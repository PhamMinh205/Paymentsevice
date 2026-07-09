using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Repositories.Categories
{
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        Task<List<Category>> GetVisibleForUserAsync(string userId, CategoryType? type = null);
        Task<Category?> GetVisibleByIdAsync(int id, string userId);
        Task<bool> HasTransactionsAsync(int id, string userId);
    }

    public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
    {
        public CategoryRepository(PaymentDbContext db) : base(db) { }

        public async Task<List<Category>> GetVisibleForUserAsync(string userId, CategoryType? type = null)
        {
            var query = Db.Categories.Where(c => c.UserId == null || c.UserId == userId);
            if (type.HasValue) query = query.Where(c => c.Type == type.Value);
            return await query.OrderBy(c => c.Type).ThenBy(c => c.Name).ToListAsync();
        }

        public Task<Category?> GetVisibleByIdAsync(int id, string userId) =>
            Db.Categories.FirstOrDefaultAsync(c => c.Id == id && (c.UserId == null || c.UserId == userId));

        public Task<bool> HasTransactionsAsync(int id, string userId) =>
            Db.Transactions.AnyAsync(t => t.CategoryId == id && t.UserId == userId);
    }
}
