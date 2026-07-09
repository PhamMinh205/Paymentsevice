using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.DTOs;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Transactions
{
    [RequireLogin]
    public class EditModel : PageModel
    {
        private readonly PaymentDbContext _db;

        public EditModel(PaymentDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public TransactionDTO Input { get; set; } = new();

        public SelectList Categories { get; set; } = default!;
        public SelectList Wallets { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var tx = await _db.Transactions
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (tx == null) return RedirectToPage("Index");

            Input = new TransactionDTO
            {
                Id = tx.Id,
                Amount = tx.Amount,
                Description = tx.Description,
                Note = tx.Note,
                CategoryId = tx.CategoryId,
                WalletId = tx.WalletId,
                TransactionDate = tx.TransactionDate
            };

            await LoadCategoriesAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadCategoriesAsync();
            if (!ModelState.IsValid) return Page();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var tx = await _db.Transactions
                .FirstOrDefaultAsync(t => t.Id == Input.Id && t.UserId == userId);
            if (tx == null) return RedirectToPage("Index");

            tx.Amount = Input.Amount;
            tx.Description = Input.Description;
            tx.Note = Input.Note;
            tx.WalletId = Input.WalletId;
            tx.CategoryId = Input.CategoryId;
            tx.TransactionDate = Input.TransactionDate;
            tx.IsAutoCategorized = false; // user đã sửa thủ công

            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật giao dịch.";
            return RedirectToPage("Index");
        }

        private async Task LoadCategoriesAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var cats = await _db.Categories
                .Where(c => c.UserId == null || c.UserId == userId)
                .OrderBy(c => c.Type).ThenBy(c => c.Name)
                .ToListAsync();
            Categories = new SelectList(cats.Select(c => new
            {
                c.Id,
                Display = $"{c.Icon} {c.Name} ({(c.Type == CategoryType.Expense ? "Chi" : "Thu")})"
            }), "Id", "Display");

            var wallets = await _db.Wallets
                .Where(w => w.UserId == userId && !w.IsArchived)
                .OrderBy(w => w.Name)
                .ToListAsync();
            Wallets = new SelectList(wallets.Select(w => new
            {
                w.Id,
                Display = $"{w.Icon} {w.Name} ({w.Currency})"
            }), "Id", "Display");
        }
    }
}
