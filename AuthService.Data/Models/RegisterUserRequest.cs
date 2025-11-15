using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Data.Models
{
    public class RegisterUserRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public Guid TenantId { get; set; }
        public bool EnableOtp { get; set; } = false;
        public bool EnableMfa { get; set; } = false;
    }
}
