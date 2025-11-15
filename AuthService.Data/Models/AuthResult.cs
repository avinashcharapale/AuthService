namespace AuthService.Data.Models
{
    public class AuthResult
    {
        public bool Requires2FA;

        public bool IsSuccess { get; set; }
        public string? Message { get; set; }

        // JWT access token
        public string? AccessToken { get; set; }

        // Refresh token
        public string? RefreshToken { get; set; }

        // Optional: token expiration
        public DateTime? ExpiresAt { get; set; }

        // Optional: user info
        public string? UserId { get; set; }
        public string? Email { get; set; }
        public string? Role { get; set; }

        // Optional: tenant info
        public Guid? TenantId { get; set; }
        public string? TenantName { get; set; }
    }
}
