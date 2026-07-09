using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Transactions
{
    [RequireLogin]
    public class DeleteModel : PageModel
    {
        private readonly PaymentDbContext _db;

        public DeleteModel(PaymentDbContext db)
        {
            _db = db;
        }

        public Transaction? Item { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            Item = await _db.Transactions
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (Item == null) return RedirectToPage("Index");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var tx = await _db.Transactions
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (tx != null)
            {
                _db.Transactions.Remove(tx);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã xoá giao dịch.";
            }
            return RedirectToPage("Index");
        }
    }
}
