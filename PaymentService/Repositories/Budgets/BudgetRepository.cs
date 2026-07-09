using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Repositories.Budgets
{
    public interface IBudgetRepository : IGenericRepository<Budget>
    {
        Task<List<Budget>> GetByUserAsync(string userId, int? year, int? month);
        Task<Budget?> GetByIdForUserAsync(int id, string userId);
        Task<Budget?> GetExistingAsync(string userId, int categoryId, int year, int month, int? excludeId = null);
        Task<decimal> GetSpentAsync(string userId, int categoryId, int year, int month);
    }

    public class BudgetRepository : GenericRepository<Budget>, IBudgetRepository
    {
        public BudgetRepository(PaymentDbContext db) : base(db) { }

        public async Task<List<Budget>> GetByUserAsync(string userId, int? year, int? month)
        {
            var query = Db.Budgets.Include(b => b.Category).Where(b => b.UserId == userId);
            if (year.HasValue) query = query.Where(b => b.Year == year.Value);
            if (month.HasValue) query = query.Where(b => b.Month == month.Value);

            return await query.OrderByDescending(b => b.Year).ThenByDescending(b => b.Month).ThenBy(b => b.Category!.Name).ToListAsync();
        }

        public Task<Budget?> GetByIdForUserAsync(int id, string userId) =>
            Db.Budgets.Include(b => b.Category).FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

        public Task<Budget?> GetExistingAsync(string userId, int categoryId, int year, int month, int? excludeId = null) =>
            Db.Budgets.FirstOrDefaultAsync(b => b.UserId == userId && b.CategoryId == categoryId && b.Year == year && b.Month == month && (!excludeId.HasValue || b.Id != excludeId.Value));

        public async Task<decimal> GetSpentAsync(string userId, int categoryId, int year, int month) =>
            await Db.Transactions
                .Where(t => t.UserId == userId && t.CategoryId == categoryId && t.TransactionDate.Year == year && t.TransactionDate.Month == month && t.Category != null && t.Category.Type == CategoryType.Expense)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;
    }
}
