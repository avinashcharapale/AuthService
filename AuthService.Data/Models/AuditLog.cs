using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Data.Models
{
    public class AuditLog
    {
        public Guid Id { get; set; }
        public string? UserId { get; set; }
        public Guid? TenantId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string? IpAddress { get; set; }

        public ApplicationUser? User { get; set; }
        public Tenant? Tenant { get; set; }
    }
}
