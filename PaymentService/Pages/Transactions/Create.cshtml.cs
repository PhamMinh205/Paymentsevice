using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.DTOs;
using PaymentService.Filters;
using PaymentService.Models;
using PaymentService.Services;

namespace PaymentService.Pages.Transactions;

[RequireLogin]
public class CreateModel : PageModel
{
    private readonly PaymentDbContext _db;
    private readonly IAiService _ai;

    public CreateModel(PaymentDbContext db, IAiService ai)
    {
        _db = db;
        _ai = ai;
    }

    [BindProperty]
    public TransactionDTO Input { get; set; } = new();

    public SelectList Categories { get; set; } = default!;
    public SelectList Wallets { get; set; } = default!;
    public bool HasWallets { get; set; }

    public async Task OnGetAsync(int? walletId)
    {
        await LoadOptionsAsync();
        if (walletId.HasValue && walletId.Value > 0)
            Input.WalletId = walletId.Value;
    }

    public async Task<IActionResult> OnPostAsync(string? action)
    {
        await LoadOptionsAsync();
        if (!HasWallets)
            return Page();

        if (!ModelState.IsValid)
            return Page();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var walletIsOwnedByUser = await _db.Wallets
            .AnyAsync(wallet => wallet.Id == Input.WalletId && wallet.UserId == userId && !wallet.IsArchived);
        if (!walletIsOwnedByUser)
        {
            ModelState.AddModelError(nameof(Input.WalletId), "Vui lòng chọn một ví hợp lệ.");
            return Page();
        }

        if (action == "ai-suggest")
        {
            ModelState.Clear();
            var categories = await GetAvailableCategoriesAsync(userId);
            var suggestedCategoryId = await _ai.SuggestCategoryAsync(Input.Description, Input.Amount, categories);
            if (suggestedCategoryId.HasValue)
            {
                Input.CategoryId = suggestedCategoryId.Value;
                var category = categories.First(item => item.Id == suggestedCategoryId.Value);
                TempData["Info"] = $"AI gợi ý: {category.Icon} {category.Name}";
            }
            else
            {
                TempData["Info"] = "AI chưa xác định được danh mục. Bạn hãy chọn thủ công nhé.";
            }

            await LoadOptionsAsync();
            return Page();
        }

        var isAutoCategorized = false;
        if (Input.CategoryId == 0)
        {
            var categories = await GetAvailableCategoriesAsync(userId);
            var suggestedCategoryId = await _ai.SuggestCategoryAsync(Input.Description, Input.Amount, categories);
            if (!suggestedCategoryId.HasValue)
            {
                ModelState.AddModelError(nameof(Input.CategoryId), "Vui lòng chọn danh mục.");
                return Page();
            }

            Input.CategoryId = suggestedCategoryId.Value;
            isAutoCategorized = true;
        }

        var categoryIsAvailable = await _db.Categories.AnyAsync(category =>
            category.Id == Input.CategoryId && (category.UserId == null || category.UserId == userId));
        if (!categoryIsAvailable)
        {
            ModelState.AddModelError(nameof(Input.CategoryId), "Danh mục không hợp lệ.");
            return Page();
        }

        _db.Transactions.Add(new Transaction
        {
            UserId = userId,
            WalletId = Input.WalletId,
            CategoryId = Input.CategoryId,
            Amount = Input.Amount,
            Description = Input.Description.Trim(),
            Note = Input.Note?.Trim(),
            TransactionDate = Input.TransactionDate,
            IsAutoCategorized = isAutoCategorized,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = isAutoCategorized
            ? $"Đã thêm “{Input.Description}” và AI đã tự phân loại."
            : $"Đã thêm giao dịch “{Input.Description}” vào dashboard.";
        return RedirectToPage("/Dashboard");
    }

    private async Task LoadOptionsAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var categories = await GetAvailableCategoriesAsync(userId);
        Categories = new SelectList(categories.Select(category => new
        {
            category.Id,
            Display = $"{category.Icon} {category.Name} · {(category.Type == CategoryType.Expense ? "Chi" : "Thu")}"
        }), "Id", "Display", Input.CategoryId);

        var wallets = await _db.Wallets
            .Where(wallet => wallet.UserId == userId && !wallet.IsArchived)
            .OrderBy(wallet => wallet.Name)
            .ToListAsync();
        HasWallets = wallets.Count > 0;
        Wallets = new SelectList(wallets.Select(wallet => new
        {
            wallet.Id,
            Display = $"{wallet.Icon} {wallet.Name} · {wallet.Currency}"
        }), "Id", "Display", Input.WalletId);
    }

    private Task<List<Category>> GetAvailableCategoriesAsync(string userId) =>
        _db.Categories
            .Where(category => category.UserId == null || category.UserId == userId)
            .OrderBy(category => category.Type)
            .ThenBy(category => category.Name)
            .ToListAsync();
}
