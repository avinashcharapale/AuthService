using Microsoft.AspNetCore.Identity;
namespace AuthService.Data.Models
{
    public class ApplicationUser : IdentityUser
    {
        public Guid TenantId { get; set; }
        public bool IsMfaEnabled { get; set; }
        public bool IsOtpEnabled { get; set; }

        public Tenant Tenant { get; set; }
        public ICollection<RefreshToken> RefreshTokens { get; set; }
        public ICollection<UserSubscription> UserSubscriptions { get; set; }
    }
}