using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Wallets
{
    [RequireLogin]
    public class IndexModel : PageModel
    {
        private readonly PaymentDbContext _db;
        public IndexModel(PaymentDbContext db) => _db = db;

        public List<WalletView> Wallets { get; set; } = new();
        public decimal TotalBalance => Wallets.Sum(w => w.Balance);

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var wallets = await _db.Wallets
                .Where(w => w.UserId == userId && !w.IsArchived)
                .OrderBy(w => w.Name)
                .ToListAsync();
            var txs = await _db.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == userId)
                .ToListAsync();

            Wallets = wallets.Select(w => new WalletView
            {
                Wallet = w,
                Income = txs.Where(t => t.WalletId == w.Id && t.Category!.Type == CategoryType.Income).Sum(t => t.Amount),
                Expense = txs.Where(t => t.WalletId == w.Id && t.Category!.Type == CategoryType.Expense).Sum(t => t.Amount)
            }).ToList();
        }

        public class WalletView
        {
            public Wallet Wallet { get; set; } = default!;
            public decimal Income { get; set; }
            public decimal Expense { get; set; }
            public decimal Balance => Wallet.InitialBalance + Income - Expense;
            public string TypeLabel => Wallet.Type switch
            {
                "Bank" => "Ngân hàng",
                "EWallet" => "Ví điện tử",
                "Savings" => "Tiết kiệm",
                "CreditCard" => "Thẻ tín dụng",
                _ => "Tiền mặt"
            };
        }
    }
}
