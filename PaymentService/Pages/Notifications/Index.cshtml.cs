using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;

namespace PaymentService.Pages.Notifications;

[RequireLogin]
public class IndexModel : PageModel
{
    private readonly PaymentDbContext _db;
    public IndexModel(PaymentDbContext db) => _db = db;
    public List<RoomNotification> Items { get; set; } = [];

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Items = await _db.RoomNotifications.Include(item => item.Room)
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.CreatedAt).Take(100).ToListAsync();
        foreach (var item in Items) item.IsRead = true;
        await _db.SaveChangesAsync();
    }
}
