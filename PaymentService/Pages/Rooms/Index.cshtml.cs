using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;

namespace PaymentService.Pages.Rooms;

[RequireLogin]
public class IndexModel : PageModel
{
    private readonly PaymentDbContext _db;
    public IndexModel(PaymentDbContext db) => _db = db;

    public List<RoomCard> Rooms { get; set; } = [];
    [BindProperty] public string JoinCode { get; set; } = string.Empty;

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Rooms = await _db.RoomMembers
            .AsNoTracking()
            .Where(member => member.UserId == userId && member.IsActive && !member.Room!.IsArchived)
            .Select(member => new RoomCard
            {
                Id = member.RoomId,
                Name = member.Room!.Name,
                Description = member.Room.Description,
                Icon = member.Room.Icon,
                Color = member.Room.Color,
                MemberCount = member.Room.Members.Count(item => item.IsActive),
                FundBalance = (member.Room.Deposits.Where(item => !item.IsDeleted).Sum(item => (decimal?)item.Amount) ?? 0)
                    - (member.Room.Expenses.Where(item => !item.IsDeleted && item.PaymentSource == Models.RoomPaymentSource.RoomFund)
                        .Sum(item => (decimal?)item.Amount) ?? 0),
                LatestActivity = member.Room.Activities.OrderByDescending(item => item.CreatedAt)
                    .Select(item => item.Description).FirstOrDefault()
            })
            .OrderBy(room => room.Name)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostJoinAsync()
    {
        var code = JoinCode.Trim().ToUpperInvariant();
        var room = await _db.ExpenseRooms.FirstOrDefaultAsync(item => item.InviteCode == code && !item.IsArchived);
        if (room is null)
        {
            TempData["Error"] = "Không tìm thấy phòng với mã này.";
            return RedirectToPage();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var existing = await _db.RoomMembers.FirstOrDefaultAsync(item => item.RoomId == room.Id && item.UserId == userId);
        if (existing is null)
        {
            var user = await _db.Users.FindAsync(userId);
            _db.RoomMembers.Add(new Models.RoomMember
            {
                RoomId = room.Id,
                UserId = userId,
                DisplayName = user?.FullName ?? User.Identity?.Name ?? "Thành viên",
                Email = user?.Email
            });
        }
        else
        {
            existing.IsActive = true;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Bạn đã tham gia phòng “{room.Name}”.";
        return RedirectToPage("Details", new { id = room.Id });
    }

    public class RoomCard
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Icon { get; set; } = "🏠";
        public string Color { get; set; } = "#7457ff";
        public int MemberCount { get; set; }
        public decimal FundBalance { get; set; }
        public string? LatestActivity { get; set; }
    }
}
