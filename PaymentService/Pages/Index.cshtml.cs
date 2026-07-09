using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PaymentService.Pages
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Đã đăng nhập → vào dashboard
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToPage("/Dashboard");
            return Page();
        }
    }
}
