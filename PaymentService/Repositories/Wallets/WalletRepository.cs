using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Repositories.Wallets
{
    public interface IWalletRepository : IGenericRepository<Wallet>
    {
        Task<List<Wallet>> GetByUserAsync(string userId, bool includeArchived = false);
        Task<Wallet?> GetByIdForUserAsync(int id, string userId);
        Task<decimal> GetBalanceAsync(int walletId, string userId);
        Task<bool> HasTransactionsAsync(int walletId, string userId);
    }

    public class WalletRepository : GenericRepository<Wallet>, IWalletRepository
    {
        public WalletRepository(PaymentDbContext db) : base(db) { }

        public async Task<List<Wallet>> GetByUserAsync(string userId, bool includeArchived = false)
        {
            var query = Db.Wallets.Where(w => w.UserId == userId);
            if (!includeArchived)
                query = query.Where(w => !w.IsArchived);

            return await query.OrderBy(w => w.Name).ToListAsync();
        }

        public async Task<Wallet?> GetByIdForUserAsync(int id, string userId) =>
            await Db.Wallets.FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);

        public async Task<decimal> GetBalanceAsync(int walletId, string userId)
        {
            var wallet = await GetByIdForUserAsync(walletId, userId);
            if (wallet == null) return 0;

            var income = await Db.Transactions
                .Where(t => t.UserId == userId && t.WalletId == walletId && t.Category != null && t.Category.Type == CategoryType.Income)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            var expense = await Db.Transactions
                .Where(t => t.UserId == userId && t.WalletId == walletId && t.Category != null && t.Category.Type == CategoryType.Expense)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            return wallet.InitialBalance + income - expense;
        }

        public Task<bool> HasTransactionsAsync(int walletId, string userId) =>
            Db.Transactions.AnyAsync(t => t.WalletId == walletId && t.UserId == userId);
    }
}
