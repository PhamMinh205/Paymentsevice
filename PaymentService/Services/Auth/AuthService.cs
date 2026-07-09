using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using PaymentService.DTOs.Auth;
using PaymentService.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PaymentService.Services.Auth
{
    public interface IAuthService
    {
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task<AuthResponse> LoginAsync(LoginRequest request);
    }

    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _config;

        public AuthService(UserManager<ApplicationUser> userManager, IConfiguration config)
        {
            _userManager = userManager;
            _config = config;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            var user = new ApplicationUser { UserName = request.UserName, Email = request.Email, FullName = request.FullName, EmailConfirmed = true };
            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
                return new AuthResponse { Succeeded = false, Message = string.Join("; ", result.Errors.Select(e => e.Description)) };

            return await CreateTokenResponseAsync(user);
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.UserNameOrEmail) ?? await _userManager.FindByNameAsync(request.UserNameOrEmail);
            if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
                return new AuthResponse { Succeeded = false, Message = "Tên đăng nhập/email hoặc mật khẩu không đúng." };

            return await CreateTokenResponseAsync(user);
        }

        private async Task<AuthResponse> CreateTokenResponseAsync(ApplicationUser user)
        {
            var expiryMinutes = int.TryParse(_config["Jwt:ExpiryMinutes"], out var minutes) ? minutes : 1440;
            var expires = DateTime.UtcNow.AddMinutes(expiryMinutes);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? string.Empty),
                new(ClaimTypes.Email, user.Email ?? string.Empty)
            };
            foreach (var role in await _userManager.GetRolesAsync(user)) claims.Add(new Claim(ClaimTypes.Role, role));
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var token = new JwtSecurityToken(_config["Jwt:Issuer"], _config["Jwt:Audience"], claims, expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return new AuthResponse { Succeeded = true, Token = new JwtSecurityTokenHandler().WriteToken(token), ExpiresAt = expires, UserId = user.Id, UserName = user.UserName ?? string.Empty, Email = user.Email ?? string.Empty, FullName = user.FullName };
        }
    }
}
