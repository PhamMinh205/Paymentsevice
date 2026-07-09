using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;
using PaymentService.Services.Rooms;

namespace PaymentService.Pages.Rooms;

[RequireLogin]
public class EditExpenseModel : PageModel
{
    private readonly PaymentDbContext _db;
    private readonly IRoomEventService _events;

    public EditExpenseModel(PaymentDbContext db, IRoomEventService events)
    {
        _db = db;
        _events = events;
    }

    public ExpenseRoom Room { get; set; } = default!;
    public List<RoomMember> Members { get; set; } = [];
    [BindProperty] public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, int expenseId)
    {
        if (!await CanAccessAsync(id)) return NotFound();
        var expense = await _db.RoomExpenses.Include(item => item.Shares)
            .FirstOrDefaultAsync(item => item.Id == expenseId && item.RoomId == id && !item.IsDeleted);
        if (expense is null) return NotFound();
        await LoadRoomAsync(id);
        Input = new InputModel
        {
            ExpenseId = expense.Id,
            Title = expense.Title,
            Amount = expense.Amount,
            Category = expense.Category,
            Note = expense.Note,
            SpentAt = expense.SpentAt,
            PaymentSource = expense.PaymentSource,
            PaidByMemberId = expense.PaidByMemberId,
            MemberIds = expense.Shares.Select(item => item.MemberId).ToList()
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await CanAccessAsync(id)) return NotFound();
        await LoadRoomAsync(id);
        var selected = Members.Where(member => Input.MemberIds.Contains(member.Id)).ToList();
        if (!ModelState.IsValid || selected.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Hãy chọn ít nhất một người sử dụng.");
            return Page();
        }

        var expense = await _db.RoomExpenses.Include(item => item.Shares)
            .FirstOrDefaultAsync(item => item.Id == Input.ExpenseId && item.RoomId == id && !item.IsDeleted);
        if (expense is null) return NotFound();
        var before = new
        {
            expense.Title, expense.Amount, expense.Category, expense.Note, expense.SpentAt,
            expense.PaymentSource, expense.PaidByMemberId,
            Shares = expense.Shares.Select(item => new { item.MemberId, item.Amount }).ToList()
        };

        expense.Title = Input.Title.Trim();
        expense.Amount = Input.Amount;
        expense.Category = Input.Category;
        expense.Note = Input.Note?.Trim();
        expense.SpentAt = Input.SpentAt;
        expense.PaymentSource = Input.PaymentSource;
        expense.PaidByMemberId = Input.PaymentSource == RoomPaymentSource.Member ? Input.PaidByMemberId : null;
        expense.UpdatedAt = DateTime.UtcNow;
        _db.RoomExpenseShares.RemoveRange(expense.Shares);

        var baseShare = Math.Floor(expense.Amount / selected.Count);
        var remainder = expense.Amount - baseShare * selected.Count;
        for (var index = 0; index < selected.Count; index++)
            expense.Shares.Add(new RoomExpenseShare { MemberId = selected[index].Id, Amount = baseShare + (index == 0 ? remainder : 0) });

        await _db.SaveChangesAsync();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _events.PublishAsync(id, userId, RoomActivityAction.Updated, "Expense", expense.Id,
            $"Đã chỉnh sửa ghi chép “{expense.Title}”.", before);
        TempData["Success"] = "Đã cập nhật ghi chép và tính lại công nợ.";
        return RedirectToPage("Details", new { id, tab = "records" });
    }

    private async Task LoadRoomAsync(int id)
    {
        Room = await _db.ExpenseRooms.AsNoTracking().FirstAsync(room => room.Id == id);
        Members = await _db.RoomMembers.AsNoTracking().Where(member => member.RoomId == id && member.IsActive)
            .OrderBy(member => member.DisplayName).ToListAsync();
    }

    private Task<bool> CanAccessAsync(int roomId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return _db.RoomMembers.AnyAsync(member => member.RoomId == roomId && member.UserId == userId && member.IsActive);
    }

    public class InputModel
    {
        public int ExpenseId { get; set; }
        [Required] public string Title { get; set; } = string.Empty;
        [Range(1, double.MaxValue)] public decimal Amount { get; set; }
        public string Category { get; set; } = "Chi tiêu chung";
        public string? Note { get; set; }
        public DateTime SpentAt { get; set; }
        public RoomPaymentSource PaymentSource { get; set; }
        public int? PaidByMemberId { get; set; }
        public List<int> MemberIds { get; set; } = [];
    }
}
