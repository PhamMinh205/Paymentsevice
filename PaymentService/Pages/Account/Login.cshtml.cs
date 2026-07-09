using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.DTOs;
using PaymentService.Models;

namespace PaymentService.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public LoginModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty]
        public LoginDTO Input { get; set; } = new();

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToPage("/Dashboard");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                u.UserName == Input.UserNameOrEmail || u.Email == Input.UserNameOrEmail);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Email/tên đăng nhập hoặc mật khẩu không đúng.");
                return Page();
            }

            var result = await _signInManager.PasswordSignInAsync(user, Input.Password, Input.RememberMe, lockoutOnFailure: false);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Email/tên đăng nhập hoặc mật khẩu không đúng.");
                return Page();
            }

            TempData["Success"] = $"Xin chào {user.FullName}!";
            return RedirectToPage("/Dashboard");
        }
    }
}
