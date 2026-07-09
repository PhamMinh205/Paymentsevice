using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Debts;

[RequireLogin]
public class IndexModel : PageModel
{
    private readonly PaymentDbContext _db;
    public IndexModel(PaymentDbContext db) => _db = db;

    public List<DebtRecord> Items { get; set; } = [];
    public decimal Receivable { get; set; }
    public decimal Payable { get; set; }
    public string Status { get; set; } = "active";
    [BindProperty] public CreateInput Input { get; set; } = new();
    [BindProperty] public PaymentInput Payment { get; set; } = new();

    public async Task OnGetAsync(string? status)
    {
        Status = status ?? "active";
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(Input.PersonName) || string.IsNullOrWhiteSpace(Input.Title) || Input.Amount <= 0)
        {
            ModelState.AddModelError(string.Empty, "Hãy nhập người liên quan, nội dung và số tiền.");
            await LoadAsync();
            return Page();
        }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        _db.DebtRecords.Add(new DebtRecord
        {
            UserId = userId,
            Direction = Input.Direction,
            PersonName = Input.PersonName.Trim(),
            Contact = Input.Contact?.Trim(),
            Title = Input.Title.Trim(),
            OriginalAmount = Input.Amount,
            StartedAt = Input.StartedAt,
            DueAt = Input.DueAt,
            Note = Input.Note?.Trim()
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã tạo khoản vay/nợ và bắt đầu theo dõi.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPaymentAsync()
    {
        ModelState.Clear();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var debt = await _db.DebtRecords.FirstOrDefaultAsync(item => item.Id == Payment.DebtId && item.UserId == userId);
        if (debt is null) return NotFound();
        var amount = Math.Min(Payment.Amount, debt.RemainingAmount);
        if (amount <= 0)
        {
            TempData["Error"] = "Số tiền thanh toán chưa hợp lệ.";
            return RedirectToPage();
        }
        debt.Payments.Add(new DebtPayment { Amount = amount, PaidAt = Payment.PaidAt, Note = Payment.Note?.Trim() });
        debt.PaidAmount += amount;
        debt.IsClosed = debt.PaidAmount >= debt.OriginalAmount;
        debt.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        TempData["Success"] = debt.IsClosed ? "Khoản vay/nợ đã được tất toán." : "Đã ghi nhận một lần thanh toán.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var debt = await _db.DebtRecords.FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId);
        if (debt is null) return NotFound();
        _db.DebtRecords.Remove(debt);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa khoản theo dõi vay/nợ.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var all = await _db.DebtRecords.AsNoTracking().Include(item => item.Payments)
            .Where(item => item.UserId == userId).OrderBy(item => item.IsClosed).ThenBy(item => item.DueAt).ToListAsync();
        Receivable = all.Where(item => item.Direction == DebtDirection.ILoaned && !item.IsClosed).Sum(item => item.RemainingAmount);
        Payable = all.Where(item => item.Direction == DebtDirection.IBorrowed && !item.IsClosed).Sum(item => item.RemainingAmount);
        Items = Status == "closed" ? all.Where(item => item.IsClosed).ToList() : all.Where(item => !item.IsClosed).ToList();
    }

    public class CreateInput
    {
        public DebtDirection Direction { get; set; }
        [Required(ErrorMessage = "Hãy nhập tên người liên quan")] public string PersonName { get; set; } = string.Empty;
        public string? Contact { get; set; }
        [Required(ErrorMessage = "Hãy nhập nội dung")] public string Title { get; set; } = string.Empty;
        [Range(1, double.MaxValue)] public decimal Amount { get; set; }
        public DateTime StartedAt { get; set; } = DateTime.Today;
        public DateTime? DueAt { get; set; }
        public string? Note { get; set; }
    }

    public class PaymentInput
    {
        public int DebtId { get; set; }
        [Range(1, double.MaxValue)] public decimal Amount { get; set; }
        public DateTime PaidAt { get; set; } = DateTime.Today;
        public string? Note { get; set; }
    }
}
