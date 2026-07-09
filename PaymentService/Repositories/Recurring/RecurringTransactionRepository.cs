using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Repositories.Recurring
{
    public interface IRecurringTransactionRepository : IGenericRepository<RecurringTransaction>
    {
        Task<List<RecurringTransaction>> GetByUserAsync(string userId);
        Task<RecurringTransaction?> GetByIdForUserAsync(int id, string userId);
        Task<List<RecurringTransaction>> GetDueAsync(DateTime asOf);
    }

    public class RecurringTransactionRepository : GenericRepository<RecurringTransaction>, IRecurringTransactionRepository
    {
        public RecurringTransactionRepository(PaymentDbContext db) : base(db) { }

        public Task<List<RecurringTransaction>> GetByUserAsync(string userId) =>
            Db.RecurringTransactions
                .Include(r => r.Wallet)
                .Include(r => r.Category)
                .Where(r => r.UserId == userId)
                .OrderBy(r => r.NextRunDate)
                .ToListAsync();

        public Task<RecurringTransaction?> GetByIdForUserAsync(int id, string userId) =>
            Db.RecurringTransactions
                .Include(r => r.Wallet)
                .Include(r => r.Category)
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        public Task<List<RecurringTransaction>> GetDueAsync(DateTime asOf) =>
            Db.RecurringTransactions
                .Include(r => r.Wallet)
                .Include(r => r.Category)
                .Where(r => r.IsActive && r.NextRunDate <= asOf && (!r.EndDate.HasValue || r.NextRunDate <= r.EndDate.Value))
                .ToListAsync();
    }
}
