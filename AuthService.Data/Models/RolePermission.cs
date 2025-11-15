using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Data.Models
{
    public class RolePermission
    {
        public string RoleId { get; set; } = string.Empty;
        public Guid PermissionId { get; set; }
        public Guid TenantId { get; set; }

        public IdentityRole Role { get; set; } = null!;
        public Permission Permission { get; set; } = null!;
        public Tenant Tenant { get; set; } = null!;
    }
}
