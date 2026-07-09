using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;
using PaymentService.Services.Rooms;

namespace PaymentService.Pages.Rooms;

[RequireLogin]
public class DetailsModel : PageModel
{
    private readonly PaymentDbContext _db;
    private readonly IRoomEventService _events;

    public DetailsModel(PaymentDbContext db, IRoomEventService events)
    {
        _db = db;
        _events = events;
    }

    public ExpenseRoom Room { get; set; } = default!;
    public RoomMember CurrentMember { get; set; } = default!;
    public List<RoomMember> Members { get; set; } = [];
    public List<RoomExpense> Expenses { get; set; } = [];
    public List<RoomDeposit> Deposits { get; set; } = [];
    public List<RoomActivity> Activities { get; set; } = [];
    public List<MemberBalance> MemberBalances { get; set; } = [];
    public decimal FundBalance { get; set; }
    public decimal TotalSpent { get; set; }
    public string ActiveTab { get; set; } = "overview";
    public string? Q { get; set; }

    [BindProperty] public DepositInput Deposit { get; set; } = new();
    [BindProperty] public ExpenseInput Expense { get; set; } = new();
    [BindProperty] public MemberInput NewMember { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, string? tab, string? q)
    {
        ActiveTab = tab ?? "overview";
        Q = q;
        return await LoadAsync(id) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostDepositAsync(int id)
    {
        if (!await CanAccessAsync(id)) return NotFound();
        ModelState.Clear();
        if (Deposit.Amount <= 0 || !await _db.RoomMembers.AnyAsync(m => m.Id == Deposit.MemberId && m.RoomId == id && m.IsActive))
        {
            TempData["Error"] = "Thông tin nạp quỹ chưa hợp lệ.";
            return RedirectToPage(new { id, tab = "fund" });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var member = await _db.RoomMembers.FindAsync(Deposit.MemberId);
        var entity = new RoomDeposit
        {
            RoomId = id,
            MemberId = Deposit.MemberId,
            Amount = Deposit.Amount,
            Note = Deposit.Note?.Trim(),
            DepositedAt = Deposit.DepositedAt,
            CreatedByUserId = userId
        };
        _db.RoomDeposits.Add(entity);
        await _db.SaveChangesAsync();
        await _events.PublishAsync(id, userId, RoomActivityAction.Deposited, "Deposit", entity.Id,
            $"{member!.DisplayName} đã nạp {entity.Amount:N0} ₫ vào quỹ.", entity);
        TempData["Success"] = "Đã nạp tiền vào quỹ phòng.";
        return RedirectToPage(new { id, tab = "fund" });
    }

    public async Task<IActionResult> OnPostExpenseAsync(int id)
    {
        if (!await CanAccessAsync(id)) return NotFound();
        ModelState.Clear();
        var members = await _db.RoomMembers.Where(m => m.RoomId == id && m.IsActive).ToListAsync();
        var selected = members.Where(m => Expense.MemberIds.Contains(m.Id)).ToList();
        if (Expense.Amount <= 0 || string.IsNullOrWhiteSpace(Expense.Title) || selected.Count == 0)
        {
            TempData["Error"] = "Hãy nhập khoản chi và chọn ít nhất một người sử dụng.";
            return RedirectToPage(new { id, tab = "records" });
        }
        if (Expense.PaymentSource == RoomPaymentSource.Member &&
            !members.Any(m => m.Id == Expense.PaidByMemberId))
        {
            TempData["Error"] = "Hãy chọn người đã thanh toán.";
            return RedirectToPage(new { id, tab = "records" });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var entity = new RoomExpense
        {
            RoomId = id,
            Title = Expense.Title.Trim(),
            Amount = Expense.Amount,
            PaymentSource = Expense.PaymentSource,
            PaidByMemberId = Expense.PaymentSource == RoomPaymentSource.Member ? Expense.PaidByMemberId : null,
            Category = Expense.Category,
            Note = Expense.Note?.Trim(),
            SpentAt = Expense.SpentAt,
            CreatedByUserId = userId
        };
        var baseShare = Math.Floor(entity.Amount / selected.Count);
        var remainder = entity.Amount - baseShare * selected.Count;
        for (var index = 0; index < selected.Count; index++)
        {
            entity.Shares.Add(new RoomExpenseShare
            {
                MemberId = selected[index].Id,
                Amount = baseShare + (index == 0 ? remainder : 0)
            });
        }

        _db.RoomExpenses.Add(entity);
        await _db.SaveChangesAsync();
        await _events.PublishAsync(id, userId, RoomActivityAction.Created, "Expense", entity.Id,
            $"Đã ghi “{entity.Title}” — {entity.Amount:N0} ₫ cho {selected.Count} người.",
            new { entity.Title, entity.Amount, entity.PaymentSource, Members = selected.Select(m => m.DisplayName) });
        TempData["Success"] = "Ghi chép mới đã được chia tiền và cập nhật công nợ.";
        return RedirectToPage(new { id, tab = "records" });
    }

    public async Task<IActionResult> OnPostAddMemberAsync(int id)
    {
        if (!await CanManageAsync(id)) return Forbid();
        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(NewMember.DisplayName))
        {
            TempData["Error"] = "Hãy nhập tên thành viên.";
            return RedirectToPage(new { id, tab = "members" });
        }

        ApplicationUser? user = null;
        if (!string.IsNullOrWhiteSpace(NewMember.Email))
            user = await _db.Users.FirstOrDefaultAsync(item => item.Email == NewMember.Email.Trim());

        if (user != null && await _db.RoomMembers.AnyAsync(m => m.RoomId == id && m.UserId == user.Id))
        {
            TempData["Error"] = "Người này đã có trong phòng.";
            return RedirectToPage(new { id, tab = "members" });
        }

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var member = new RoomMember
        {
            RoomId = id,
            UserId = user?.Id,
            DisplayName = user?.FullName ?? NewMember.DisplayName.Trim(),
            Email = NewMember.Email?.Trim(),
            Role = RoomMemberRole.Member
        };
        _db.RoomMembers.Add(member);
        await _db.SaveChangesAsync();
        await _events.PublishAsync(id, actorId, RoomActivityAction.MemberAdded, "Member", member.Id,
            $"{member.DisplayName} đã được thêm vào phòng.", member);
        TempData["Success"] = user == null
            ? "Đã thêm thành viên dạng khách. Khi họ có tài khoản, bạn có thể liên kết bằng email."
            : "Đã thêm thành viên và họ sẽ nhận được thông báo.";
        return RedirectToPage(new { id, tab = "members" });
    }

    public async Task<IActionResult> OnPostDeleteExpenseAsync(int id, int expenseId)
    {
        if (!await CanAccessAsync(id)) return NotFound();
        var entity = await _db.RoomExpenses
            .Include(item => item.Shares)
            .FirstOrDefaultAsync(item => item.Id == expenseId && item.RoomId == id && !item.IsDeleted);
        if (entity is null) return NotFound();

        var snapshot = new { entity.Title, entity.Amount, entity.Category, entity.SpentAt, Shares = entity.Shares.Select(s => new { s.MemberId, s.Amount }) };
        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _events.PublishAsync(id, userId, RoomActivityAction.Deleted, "Expense", entity.Id,
            $"Đã xóa ghi chép “{entity.Title}” ({entity.Amount:N0} ₫).", snapshot);
        TempData["Success"] = "Đã xóa ghi chép. Dữ liệu vẫn còn trong lịch sử phòng.";
        return RedirectToPage(new { id, tab = "records" });
    }

    public async Task<IActionResult> OnPostDeleteDepositAsync(int id, int depositId)
    {
        if (!await CanManageAsync(id)) return Forbid();
        var entity = await _db.RoomDeposits.Include(item => item.Member)
            .FirstOrDefaultAsync(item => item.Id == depositId && item.RoomId == id && !item.IsDeleted);
        if (entity is null) return NotFound();
        entity.IsDeleted = true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _db.SaveChangesAsync();
        await _events.PublishAsync(id, userId, RoomActivityAction.Deleted, "Deposit", entity.Id,
            $"Đã xóa lần nạp {entity.Amount:N0} ₫ của {entity.Member!.DisplayName}.", entity);
        TempData["Success"] = "Đã xóa lần nạp tiền và cập nhật lại quỹ.";
        return RedirectToPage(new { id, tab = "fund" });
    }

    private async Task<bool> LoadAsync(int roomId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        CurrentMember = await _db.RoomMembers.AsNoTracking()
            .FirstOrDefaultAsync(member => member.RoomId == roomId && member.UserId == userId && member.IsActive) ?? null!;
        if (CurrentMember is null) return false;

        Room = await _db.ExpenseRooms.AsNoTracking().FirstAsync(room => room.Id == roomId);
        Members = await _db.RoomMembers.AsNoTracking().Where(m => m.RoomId == roomId && m.IsActive)
            .OrderByDescending(m => m.Role).ThenBy(m => m.DisplayName).ToListAsync();
        Expenses = await _db.RoomExpenses.AsNoTracking()
            .Include(e => e.PaidByMember).Include(e => e.Shares).ThenInclude(s => s.Member)
            .Where(e => e.RoomId == roomId && !e.IsDeleted &&
                (string.IsNullOrWhiteSpace(Q) || e.Title.Contains(Q) || e.Category.Contains(Q)))
            .OrderByDescending(e => e.SpentAt).ThenByDescending(e => e.Id).Take(200).ToListAsync();
        Deposits = await _db.RoomDeposits.AsNoTracking().Include(d => d.Member)
            .Where(d => d.RoomId == roomId && !d.IsDeleted)
            .OrderByDescending(d => d.DepositedAt).ThenByDescending(d => d.Id).Take(200).ToListAsync();
        Activities = await _db.RoomActivities.AsNoTracking().Include(a => a.ActorUser)
            .Where(a => a.RoomId == roomId).OrderByDescending(a => a.CreatedAt).Take(100).ToListAsync();

        TotalSpent = Expenses.Sum(e => e.Amount);
        FundBalance = Deposits.Sum(d => d.Amount) -
            Expenses.Where(e => e.PaymentSource == RoomPaymentSource.RoomFund).Sum(e => e.Amount);
        MemberBalances = Members.Select(member =>
        {
            var deposited = Deposits.Where(d => d.MemberId == member.Id).Sum(d => d.Amount);
            var paid = Expenses.Where(e => e.PaymentSource == RoomPaymentSource.Member && e.PaidByMemberId == member.Id).Sum(e => e.Amount);
            var used = Expenses.SelectMany(e => e.Shares).Where(s => s.MemberId == member.Id).Sum(s => s.Amount);
            return new MemberBalance(member, deposited, paid, used, deposited + paid - used);
        }).OrderByDescending(item => item.Net).ToList();
        return true;
    }

    private Task<bool> CanAccessAsync(int roomId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return _db.RoomMembers.AnyAsync(m => m.RoomId == roomId && m.UserId == userId && m.IsActive);
    }

    private Task<bool> CanManageAsync(int roomId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return _db.RoomMembers.AnyAsync(m => m.RoomId == roomId && m.UserId == userId && m.IsActive && m.Role == RoomMemberRole.Owner);
    }

    public record MemberBalance(RoomMember Member, decimal Deposited, decimal Paid, decimal Used, decimal Net);

    public class DepositInput
    {
        public int MemberId { get; set; }
        [Range(1, double.MaxValue)] public decimal Amount { get; set; }
        public string? Note { get; set; }
        public DateTime DepositedAt { get; set; } = DateTime.Today;
    }

    public class ExpenseInput
    {
        public string Title { get; set; } = string.Empty;
        [Range(1, double.MaxValue)] public decimal Amount { get; set; }
        public RoomPaymentSource PaymentSource { get; set; }
        public int? PaidByMemberId { get; set; }
        public string Category { get; set; } = "Chi tiêu chung";
        public string? Note { get; set; }
        public DateTime SpentAt { get; set; } = DateTime.Today;
        public List<int> MemberIds { get; set; } = [];
    }

    public class MemberInput
    {
        public string DisplayName { get; set; } = string.Empty;
        [EmailAddress] public string? Email { get; set; }
    }
}
