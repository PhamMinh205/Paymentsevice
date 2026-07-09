using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages;

[RequireLogin]
public class DashboardModel : PageModel
{
    private readonly PaymentDbContext _db;

    public DashboardModel(PaymentDbContext db) => _db = db;

    public string DisplayName { get; set; } = "bạn";
    public string MonthMessage { get; set; } = string.Empty;
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
    public decimal Balance => TotalIncome - TotalExpense;
    public decimal TotalWalletBalance => ActiveWallets.Sum(wallet => wallet.Balance);
    public int TransactionCount { get; set; }
    public List<Transaction> RecentTransactions { get; set; } = [];
    public List<CategoryStat> ExpenseByCategory { get; set; } = [];
    public List<DailyStat> Last7Days { get; set; } = [];
    public List<WalletSummary> ActiveWallets { get; set; } = [];

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(item => item.Id == userId);
        DisplayName = string.IsNullOrWhiteSpace(user?.FullName) ? User.Identity?.Name ?? "bạn" : user.FullName.Split(' ')[^1];

        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var monthTransactions = await _db.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Category)
            .Where(transaction => transaction.UserId == userId && transaction.TransactionDate >= monthStart)
            .ToListAsync();

        TotalIncome = monthTransactions
            .Where(transaction => transaction.Category?.Type == CategoryType.Income)
            .Sum(transaction => transaction.Amount);
        TotalExpense = monthTransactions
            .Where(transaction => transaction.Category?.Type == CategoryType.Expense)
            .Sum(transaction => transaction.Amount);
        TransactionCount = monthTransactions.Count;

        MonthMessage = TransactionCount == 0
            ? "Hãy ghi lại giao dịch đầu tiên để dashboard bắt đầu kể câu chuyện tiền bạc của bạn."
            : Balance >= 0
                ? $"Tháng này bạn đang giữ lại {Balance:N0} ₫ sau chi tiêu. Một nhịp khá đẹp."
                : $"Chi tiêu đang cao hơn thu nhập {Math.Abs(Balance):N0} ₫. Mình cùng nhìn kỹ nhé.";

        RecentTransactions = await _db.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Category)
            .Include(transaction => transaction.Wallet)
            .Where(transaction => transaction.UserId == userId)
            .OrderByDescending(transaction => transaction.TransactionDate)
            .ThenByDescending(transaction => transaction.Id)
            .Take(7)
            .ToListAsync();

        ExpenseByCategory = monthTransactions
            .Where(transaction => transaction.Category?.Type == CategoryType.Expense)
            .GroupBy(transaction => new { transaction.Category!.Name, transaction.Category.Color })
            .Select(group => new CategoryStat(group.Key.Name, group.Key.Color, group.Sum(transaction => transaction.Amount)))
            .OrderByDescending(category => category.Total)
            .ToList();

        var from = DateTime.Today.AddDays(-6);
        var dailyExpenses = await _db.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Category)
            .Where(transaction => transaction.UserId == userId
                && transaction.TransactionDate >= from
                && transaction.Category!.Type == CategoryType.Expense)
            .ToListAsync();

        Last7Days = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var date = from.AddDays(offset);
                return new DailyStat(date, dailyExpenses
                    .Where(transaction => transaction.TransactionDate.Date == date)
                    .Sum(transaction => transaction.Amount));
            })
            .ToList();

        var wallets = await _db.Wallets
            .AsNoTracking()
            .Where(wallet => wallet.UserId == userId && !wallet.IsArchived)
            .OrderBy(wallet => wallet.CreatedAt)
            .ToListAsync();

        var allTransactions = await _db.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Category)
            .Where(transaction => transaction.UserId == userId)
            .ToListAsync();

        ActiveWallets = wallets.Select(wallet =>
        {
            var walletTransactions = allTransactions.Where(transaction => transaction.WalletId == wallet.Id);
            var income = walletTransactions.Where(transaction => transaction.Category?.Type == CategoryType.Income).Sum(transaction => transaction.Amount);
            var expense = walletTransactions.Where(transaction => transaction.Category?.Type == CategoryType.Expense).Sum(transaction => transaction.Amount);
            return new WalletSummary(
                wallet.Id,
                wallet.Name,
                wallet.Icon,
                wallet.Color,
                GetWalletTypeLabel(wallet.Type),
                wallet.InitialBalance + income - expense);
        }).ToList();
    }

    private static string GetWalletTypeLabel(string type) => type switch
    {
        "Bank" => "Ngân hàng",
        "EWallet" => "Ví điện tử",
        "Savings" => "Tiết kiệm",
        "CreditCard" => "Thẻ tín dụng",
        _ => "Tiền mặt"
    };

    public record CategoryStat(string Name, string Color, decimal Total);
    public record DailyStat(DateTime Date, decimal Total);
    public record WalletSummary(int Id, string Name, string Icon, string Color, string TypeLabel, decimal Balance);
}
