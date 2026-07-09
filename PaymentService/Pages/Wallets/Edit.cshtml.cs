using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.DTOs;
using PaymentService.Filters;

namespace PaymentService.Pages.Wallets
{
    [RequireLogin]
    public class EditModel : PageModel
    {
        private readonly PaymentDbContext _db;
        public EditModel(PaymentDbContext db) => _db = db;

        [BindProperty]
        public WalletDTO Input { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);
            if (wallet == null) return RedirectToPage("Index");

            Input = new WalletDTO
            {
                Id = wallet.Id,
                Name = wallet.Name,
                Type = wallet.Type,
                InitialBalance = wallet.InitialBalance,
                Currency = wallet.Currency,
                Icon = wallet.Icon,
                Color = wallet.Color
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.Id == Input.Id && w.UserId == userId);
            if (wallet == null) return RedirectToPage("Index");

            wallet.Name = Input.Name;
            wallet.Type = Input.Type;
            wallet.InitialBalance = Input.InitialBalance;
            wallet.Currency = Input.Currency;
            wallet.Icon = Input.Icon;
            wallet.Color = Input.Color;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật ví.";
            return RedirectToPage("Index");
        }

        public async Task<IActionResult> OnPostArchiveAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);
            if (wallet != null)
            {
                wallet.IsArchived = true;
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã lưu trữ ví.";
            }
            return RedirectToPage("Index");
        }
    }
}
