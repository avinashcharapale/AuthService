using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Data.Models
{
    public class FeatureFlag
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string FeatureName { get; set; }
        public bool IsEnabled { get; set; }

        public Tenant Tenant { get; set; }
    }
}
