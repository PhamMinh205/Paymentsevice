using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Transactions
{
    [RequireLogin]
    public class IndexModel : PageModel
    {
        private readonly PaymentDbContext _db;

        public IndexModel(PaymentDbContext db)
        {
            _db = db;
        }

        public List<Transaction> Items { get; set; } = new();

        public string? Q { get; set; }
        public int? CategoryId { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? WalletId { get; set; }
        public CategoryType? Type { get; set; }

        public List<Category> AllCategories { get; set; } = new();
        public List<Wallet> AllWallets { get; set; } = new();

        public async Task OnGetAsync(string? q, int? categoryId, int? walletId, CategoryType? type, DateTime? from, DateTime? to)
        {
            Q = q;
            CategoryId = categoryId;
            From = from;
            To = to;
            WalletId = walletId;
            Type = type;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            AllCategories = await _db.Categories.Where(c => c.UserId == null || c.UserId == userId).OrderBy(c => c.Name).ToListAsync();
            AllWallets = await _db.Wallets.Where(w => w.UserId == userId && !w.IsArchived).OrderBy(w => w.Name).ToListAsync();

            var query = _db.Transactions
                .Include(t => t.Category)
                .Include(t => t.Wallet)
                .Where(t => t.UserId == userId);

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(t => t.Description.Contains(q) || (t.Note != null && t.Note.Contains(q)));
            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(t => t.CategoryId == categoryId.Value);
            if (walletId.HasValue && walletId.Value > 0)
                query = query.Where(t => t.WalletId == walletId.Value);
            if (type.HasValue)
                query = query.Where(t => t.Category!.Type == type.Value);
            if (from.HasValue)
                query = query.Where(t => t.TransactionDate >= from.Value);
            if (to.HasValue)
                query = query.Where(t => t.TransactionDate <= to.Value);

            Items = await query
                .OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.Id)
                .Take(200)
                .ToListAsync();
        }
    }
}
