using AuthService.Core.Services;
using AuthService.Data.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Net;
namespace AuthService.Core.Services
{
    public interface IUserService
    {
        Task<IdentityResult> RegisterAsync(RegisterUserRequest request);
        Task<IdentityResult> ConfirmEmailAsync(string userId, string token);
    }
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _dbContext;
        private readonly IEmailService _emailService;
        private readonly IOtpService _otpService;
        private readonly IAuditLogger _auditLogger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IUrlHelperFactory _urlHelperFactory;


        public UserService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext dbContext,
            IEmailService emailService,
            IOtpService otpService,
            IAuditLogger auditLogger,
            IHttpContextAccessor httpContextAccessor,IUrlHelperFactory urlHelperFactory)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _dbContext = dbContext;
            _emailService = emailService;
            _otpService = otpService;
            _auditLogger = auditLogger;
            _httpContextAccessor = httpContextAccessor;
            _urlHelperFactory = urlHelperFactory;

        }

        public async Task<IdentityResult> RegisterAsync(RegisterUserRequest request)
        {
            var tenant = await _dbContext.Tenants.FindAsync(request.TenantId);
            if (tenant == null || !tenant.IsActive)
                return IdentityResult.Failed(new IdentityError { Description = "Invalid or inactive tenant." });

            var flag = await _dbContext.FeatureFlags
                .FirstOrDefaultAsync(f => f.TenantId == request.TenantId && f.FeatureName == "EnableRegistration");

            if (flag == null || !flag.IsEnabled)
                return IdentityResult.Failed(new IdentityError { Description = "Registration is disabled for this tenant." });

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                TenantId = request.TenantId,
                IsOtpEnabled = request.EnableOtp,
                IsMfaEnabled = request.EnableMfa,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded) return result;

            await _userManager.AddToRoleAsync(user, "User");

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var urlHelper = GetUrlHelper();
            var link = urlHelper.Action("ConfirmEmail", "Auth", new
            {
                userId = user.Id,
                token = WebUtility.UrlEncode(token)
            }, protocol: "https");

            //await _userManager.SetTwoFactorEnabledAsync(user, true);

            await _emailService.SendAsync(user.Email, "Confirm your email", $"Click to confirm: {link}");

            if (request.EnableOtp)
            {
                var otp = _otpService.GenerateOtp(user.Email);
                await _otpService.SendOtpAsync(user.Email, otp.Code);
            }

            await _auditLogger.LogAsync(user.Id, request.TenantId, "UserRegistered", $"User {user.Email} registered");

            return IdentityResult.Success;
        }

        public async Task<IdentityResult> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return IdentityResult.Failed(new IdentityError { Description = "User not found." });

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (result.Succeeded)
            {
                await _auditLogger.LogAsync(user.Id, user.TenantId, "EmailConfirmed", $"User {user.Email} confirmed email");
            }

            return result;
        }

        private IUrlHelper GetUrlHelper()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            var actionContext = new ActionContext
            {
                HttpContext = httpContext!,
                RouteData = httpContext.GetRouteData(),
                ActionDescriptor = new ActionDescriptor()
            };

            return _urlHelperFactory.GetUrlHelper(actionContext);
        }

    }
}