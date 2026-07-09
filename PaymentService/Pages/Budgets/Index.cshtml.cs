using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Budgets;

[RequireLogin]
public class IndexModel : PageModel
{
    private readonly PaymentDbContext _db;
    public IndexModel(PaymentDbContext db) => _db = db;
    public int Month { get; set; }
    public int Year { get; set; }
    public List<Category> Categories { get; set; } = [];
    public List<BudgetView> Items { get; set; } = [];
    [BindProperty] public InputModel Input { get; set; } = new();

    public async Task OnGetAsync(int? month, int? year)
    {
        Month = month ?? DateTime.Today.Month; Year = year ?? DateTime.Today.Year;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync(int month, int year)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var existing = await _db.Budgets.FirstOrDefaultAsync(item => item.UserId == userId && item.CategoryId == Input.CategoryId && item.Month == month && item.Year == year);
        if (Input.LimitAmount <= 0)
        {
            TempData["Error"] = "Hạn mức phải lớn hơn 0.";
            return RedirectToPage(new { month, year });
        }
        if (existing is null)
            _db.Budgets.Add(new Budget { UserId = userId, CategoryId = Input.CategoryId, Month = month, Year = year, LimitAmount = Input.LimitAmount, AlertThresholdPercent = Input.AlertThresholdPercent });
        else
        {
            existing.LimitAmount = Input.LimitAmount;
            existing.AlertThresholdPercent = Input.AlertThresholdPercent;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã lưu hạn mức chi tiêu.";
        return RedirectToPage(new { month, year });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, int month, int year)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var item = await _db.Budgets.FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == userId);
        if (item is not null) { _db.Budgets.Remove(item); await _db.SaveChangesAsync(); }
        return RedirectToPage(new { month, year });
    }

    private async Task LoadAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Categories = await _db.Categories.Where(item => (item.UserId == null || item.UserId == userId) && item.Type == CategoryType.Expense).OrderBy(item => item.Name).ToListAsync();
        var budgets = await _db.Budgets.Include(item => item.Category).Where(item => item.UserId == userId && item.Month == Month && item.Year == Year).ToListAsync();
        var start = new DateTime(Year, Month, 1); var end = start.AddMonths(1);
        var spent = await _db.Transactions.Include(item => item.Category).Where(item => item.UserId == userId && item.TransactionDate >= start && item.TransactionDate < end && item.Category!.Type == CategoryType.Expense).ToListAsync();
        Items = budgets.Select(item =>
        {
            var value = spent.Where(transaction => transaction.CategoryId == item.CategoryId).Sum(transaction => transaction.Amount);
            return new BudgetView(item, value, item.LimitAmount <= 0 ? 0 : value / item.LimitAmount * 100);
        }).OrderByDescending(item => item.Percent).ToList();
    }

    public record BudgetView(Budget Budget, decimal Spent, decimal Percent);
    public class InputModel
    {
        public int CategoryId { get; set; }
        [Range(1, double.MaxValue)] public decimal LimitAmount { get; set; }
        [Range(1, 100)] public int AlertThresholdPercent { get; set; } = 80;
    }
}
