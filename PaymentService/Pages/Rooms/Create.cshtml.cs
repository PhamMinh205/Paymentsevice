using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;
using PaymentService.Services.Rooms;

namespace PaymentService.Pages.Rooms;

[RequireLogin]
public class CreateModel : PageModel
{
    private readonly PaymentDbContext _db;
    private readonly IRoomEventService _events;

    public CreateModel(PaymentDbContext db, IRoomEventService events)
    {
        _db = db;
        _events = events;
    }

    [BindProperty] public InputModel Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var user = await _db.Users.FindAsync(userId);
        var room = new ExpenseRoom
        {
            Name = Input.Name.Trim(),
            Description = Input.Description?.Trim(),
            Icon = Input.Icon,
            Color = Input.Color,
            CreatedByUserId = userId,
            InviteCode = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()
        };
        room.Members.Add(new RoomMember
        {
            UserId = userId,
            DisplayName = user?.FullName ?? User.Identity?.Name ?? "Chủ phòng",
            Email = user?.Email,
            Role = RoomMemberRole.Owner
        });
        _db.ExpenseRooms.Add(room);
        await _db.SaveChangesAsync();
        await _events.PublishAsync(room.Id, userId, RoomActivityAction.Created, "Room", room.Id,
            $"{room.Name} đã được tạo.");

        TempData["Success"] = $"Đã tạo phòng “{room.Name}”.";
        return RedirectToPage("Details", new { id = room.Id });
    }

    public class InputModel
    {
        [Required(ErrorMessage = "Hãy đặt tên cho phòng")]
        [StringLength(100)] public string Name { get; set; } = string.Empty;
        [StringLength(500)] public string? Description { get; set; }
        public string Icon { get; set; } = "🏠";
        public string Color { get; set; } = "#7457ff";
    }
}
