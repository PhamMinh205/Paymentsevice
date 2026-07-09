using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.DTOs.Transactions;
using PaymentService.Models;

namespace PaymentService.Repositories.Transactions
{
    public interface ITransactionRepository : IGenericRepository<Transaction> { Task<List<Transaction>> GetByUserAsync(string userId, TransactionFilter filter); Task<Transaction?> GetByIdForUserAsync(int id, string userId); }
    public class TransactionRepository : GenericRepository<Transaction>, ITransactionRepository
    {
        public TransactionRepository(PaymentDbContext db) : base(db) { }
        public async Task<List<Transaction>> GetByUserAsync(string userId, TransactionFilter f)
        {
            var q = Db.Transactions.Include(t=>t.Category).Include(t=>t.Wallet).Where(t=>t.UserId==userId);
            if (f.From.HasValue) q=q.Where(t=>t.TransactionDate>=f.From.Value); if (f.To.HasValue) q=q.Where(t=>t.TransactionDate<=f.To.Value); if (f.CategoryId.HasValue) q=q.Where(t=>t.CategoryId==f.CategoryId); if (f.WalletId.HasValue) q=q.Where(t=>t.WalletId==f.WalletId); if (f.Type.HasValue) q=q.Where(t=>t.Category!=null && t.Category.Type==f.Type);
            return await q.OrderByDescending(t=>t.TransactionDate).ThenByDescending(t=>t.Id).ToListAsync();
        }
        public Task<Transaction?> GetByIdForUserAsync(int id, string userId) => Db.Transactions.Include(t=>t.Category).Include(t=>t.Wallet).FirstOrDefaultAsync(t=>t.Id==id && t.UserId==userId);
    }
}
