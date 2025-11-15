using AuthService.Data;
using AuthService.Data.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
namespace AuthService.Core.Services
{
    public interface IAuthenticationService
    {
        Task<AuthResult> LoginAsync(LoginRequest request);
        Task<AuthResult> RefreshTokenAsync(string token);
        Task<AuthResult> SendOtpAsync(string emailOrPhone);
        Task<AuthResult> ValidateOtpAsync(string emailOrPhone, string code);
        Task<AuthResult> VerifyMfaAsync(string userId, string code);
    }
    public class AuthenticationService : IAuthenticationService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _db;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public AuthenticationService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext db, IEmailService emailService,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration config)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
            _config = config;
            _emailService = emailService;
            _httpContextAccessor = httpContextAccessor;
        }
        
        private string GetTenantDomain()
        {
            return _httpContextAccessor.HttpContext?.Items["TenantDomain"]?.ToString();
        }
        public async Task<AuthResult> LoginAsync(LoginRequest request)
        {
            var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Domain == request.TenantDomain);
            if (tenant == null || !tenant.IsActive)
                return new AuthResult { IsSuccess = false, Message = "Invalid tenant" };

            var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                u.Email == request.Email && u.TenantId == tenant.Id);

            if (user == null)
                return new AuthResult { IsSuccess = false, Message = "Invalid credentials" };

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!result.Succeeded)
                return new AuthResult { IsSuccess = false, Message = "Invalid credentials" };

            // 🔐 Check if 2FA is enabled
            if (await _userManager.GetTwoFactorEnabledAsync(user))
            {
                var token = await _userManager.GenerateTwoFactorTokenAsync(user, "Email");
                await _emailService.SendAsync(user.Email, "Your 2FA Code", $"Code: {token}");

                return new AuthResult
                {
                    IsSuccess = false,
                    Requires2FA = true,
                    UserId = user.Id,
                    Message = "2FA code sent to your email"
                };
            }

            // ✅ Issue tokens if 2FA is not required
            var jwt = GenerateJwt(user, tenant);
            var refreshToken = GenerateRefreshToken(user, tenant);

            _db.RefreshTokens.Add(refreshToken);
            await _db.SaveChangesAsync();

            return new AuthResult
            {
                IsSuccess = true,
                AccessToken = jwt,
                RefreshToken = refreshToken.Token,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                UserId = user.Id,
                Email = user.Email,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault(),
                TenantId = tenant.Id,
                TenantName = tenant.Name
            };
        }

        public async Task<AuthResult> RefreshTokenAsync(string token)
        {
            var stored = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.Token == token && !r.IsRevoked);
            if (stored == null || stored.ExpiresAt < DateTime.UtcNow)
                return new AuthResult { IsSuccess = false, Message = "Invalid or expired refresh token" };

            var user = await _userManager.FindByIdAsync(stored.UserId.ToString());
            var tenant = await _db.Tenants.FindAsync(stored.TenantId);

            stored.IsRevoked = true;
            var newToken = GenerateRefreshToken(user, tenant);
            _db.RefreshTokens.Add(newToken);
            await _db.SaveChangesAsync();

            return new AuthResult
            {
                IsSuccess = true,
                AccessToken = GenerateJwt(user, tenant),
                RefreshToken = newToken.Token,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                UserId = user.Id,
                Email = user.Email,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault(),
                TenantId = tenant.Id,
                TenantName = tenant.Name
            };
        }

        public async Task<AuthResult> SendOtpAsync(string emailOrPhone)
        {
            var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                u.Email == emailOrPhone || u.PhoneNumber == emailOrPhone);

            if (user == null)
                return new AuthResult { IsSuccess = false, Message = "User not found" };

            var code = new Random().Next(100000, 999999).ToString();
            var otp = new OtpToken
            {
                EmailOrPhone = emailOrPhone,
                Code = code,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                IsUsed = false
            };

            _db.OtpTokens.Add(otp);
            await _db.SaveChangesAsync();

            // TODO: Send OTP via email/SMS

            return new AuthResult { IsSuccess = true, Message = "OTP sent" };
        }

        public async Task<AuthResult> ValidateOtpAsync(string emailOrPhone, string code)
        {
            var otp = await _db.OtpTokens.FirstOrDefaultAsync(o =>
                o.EmailOrPhone == emailOrPhone && o.Code == code && !o.IsUsed);

            if (otp == null || otp.ExpiresAt < DateTime.UtcNow)
                return new AuthResult { IsSuccess = false, Message = "Invalid or expired OTP" };

            var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                u.Email == emailOrPhone || u.PhoneNumber == emailOrPhone);

            if (user == null)
                return new AuthResult { IsSuccess = false, Message = "User not found" };

            var tenant = await _db.Tenants.FindAsync(user.TenantId);

            otp.IsUsed = true;
            await _db.SaveChangesAsync();

            return new AuthResult
            {
                IsSuccess = true,
                AccessToken = GenerateJwt(user, tenant),
                RefreshToken = GenerateRefreshToken(user, tenant).Token,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                UserId = user.Id,
                Email = user.Email,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault(),
                TenantId = tenant.Id,
                TenantName = tenant.Name
            };
        }

        public async Task<AuthResult> VerifyMfaAsync(string userId, string code)
        {
            // For demo: accept "123456" as valid MFA code
            if (code != "123456")
                return new AuthResult { IsSuccess = false, Message = "Invalid MFA code" };

            var user = await _userManager.FindByIdAsync(userId);
            var tenant = await _db.Tenants.FindAsync(user.TenantId);

            return new AuthResult
            {
                IsSuccess = true,
                AccessToken = GenerateJwt(user, tenant),
                RefreshToken = GenerateRefreshToken(user, tenant).Token,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                UserId = user.Id,
                Email = user.Email,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault(),
                TenantId = tenant.Id,
                TenantName = tenant.Name
            };
        }

        private string GenerateJwt(ApplicationUser user, Tenant tenant)
        {
            var claims = new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim("email", user.Email),
            new Claim("tenant", tenant.Id.ToString()),
            new Claim(ClaimTypes.Role, "User")
        };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private RefreshToken GenerateRefreshToken(ApplicationUser user, Tenant tenant)
        {
            return new RefreshToken
            {
                Token = Guid.NewGuid().ToString(),
                UserId = Guid.Parse(user.Id),
                TenantId = tenant.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedByIp = "127.0.0.1"
            };
        }

        public async Task<AuthResult> Verify2FAAsync(string userId, string code)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new AuthResult { IsSuccess = false, Message = "User not found" };

            var isValid = await _userManager.VerifyTwoFactorTokenAsync(user, "Email", code);
            if (!isValid)
                return new AuthResult { IsSuccess = false, Message = "Invalid 2FA code" };

            var tenant = await _db.Tenants.FindAsync(user.TenantId);
            var jwt = GenerateJwt(user, tenant);
            var refreshToken = GenerateRefreshToken(user, tenant);

            _db.RefreshTokens.Add(refreshToken);
            await _db.SaveChangesAsync();

            return new AuthResult
            {
                IsSuccess = true,
                AccessToken = jwt,
                RefreshToken = refreshToken.Token,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                UserId = user.Id,
                Email = user.Email,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault(),
                TenantId = tenant.Id,
                TenantName = tenant.Name
            };
        }
    }
}