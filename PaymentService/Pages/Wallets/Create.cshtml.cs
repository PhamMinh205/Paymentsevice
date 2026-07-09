using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PaymentService.Data;
using PaymentService.DTOs;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Wallets;

[RequireLogin]
public class CreateModel : PageModel
{
    private readonly PaymentDbContext _db;

    public CreateModel(PaymentDbContext db) => _db = db;

    [BindProperty]
    public WalletDTO Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        _db.Wallets.Add(new Wallet
        {
            UserId = userId,
            Name = Input.Name.Trim(),
            Type = Input.Type,
            InitialBalance = Input.InitialBalance,
            Currency = Input.Currency,
            Icon = Input.Icon,
            Color = Input.Color,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã tạo ví “{Input.Name}”. Bạn có thể thêm giao dịch ngay.";
        return RedirectToPage("/Dashboard");
    }
}
