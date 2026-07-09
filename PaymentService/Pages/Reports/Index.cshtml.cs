using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;
using PaymentService.Services.Reports;

namespace PaymentService.Pages.Reports;

[RequireLogin]
public class IndexModel : PageModel
{
    private readonly PaymentDbContext _db;
    private readonly IDocumentExportService _documents;
    public IndexModel(PaymentDbContext db, IDocumentExportService documents) { _db = db; _documents = documents; }

    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public int Count { get; set; }
    public List<CategoryItem> Categories { get; set; } = [];
    public List<DailyItem> Daily { get; set; } = [];
    public List<Transaction> TopExpenses { get; set; } = [];

    public async Task OnGetAsync(DateTime? from, DateTime? to)
    {
        From = from ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        To = to ?? DateTime.Today;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var items = await _db.Transactions.AsNoTracking().Include(item => item.Category).Include(item => item.Wallet)
            .Where(item => item.UserId == userId && item.TransactionDate >= From && item.TransactionDate < To.Date.AddDays(1))
            .ToListAsync();
        Income = items.Where(item => item.Category?.Type == CategoryType.Income).Sum(item => item.Amount);
        Expense = items.Where(item => item.Category?.Type == CategoryType.Expense).Sum(item => item.Amount);
        Count = items.Count;
        Categories = items.Where(item => item.Category?.Type == CategoryType.Expense)
            .GroupBy(item => new { item.Category!.Name, item.Category.Color })
            .Select(group => new CategoryItem(group.Key.Name, group.Key.Color, group.Sum(item => item.Amount)))
            .OrderByDescending(item => item.Total).ToList();
        Daily = Enumerable.Range(0, (To.Date - From.Date).Days + 1).Select(offset =>
        {
            var date = From.Date.AddDays(offset);
            return new DailyItem(date,
                items.Where(item => item.TransactionDate.Date == date && item.Category?.Type == CategoryType.Income).Sum(item => item.Amount),
                items.Where(item => item.TransactionDate.Date == date && item.Category?.Type == CategoryType.Expense).Sum(item => item.Amount));
        }).ToList();
        TopExpenses = items.Where(item => item.Category?.Type == CategoryType.Expense)
            .OrderByDescending(item => item.Amount).Take(8).ToList();
    }

    public async Task<IActionResult> OnGetExcelAsync(DateTime? from, DateTime? to)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var bytes = await _documents.ExportExcelAsync(userId, from, to);
        return File(bytes, "application/vnd.ms-excel", $"monyx-{DateTime.Now:yyyyMMddHHmm}.xls");
    }

    public async Task<IActionResult> OnGetPdfAsync(DateTime? from, DateTime? to)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var bytes = await _documents.ExportPdfAsync(userId, from, to);
        return File(bytes, "application/pdf", $"monyx-report-{DateTime.Now:yyyyMMddHHmm}.pdf");
    }

    public record CategoryItem(string Name, string Color, decimal Total);
    public record DailyItem(DateTime Date, decimal Income, decimal Expense);
}
