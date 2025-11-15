using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Data.Models
{
    public class UserSubscription
    {
        public Guid Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public Guid PlanId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsCancelled { get; set; } = false;

        public ApplicationUser User { get; set; } = null!;
        public SubscriptionPlan Plan { get; set; } = null!;
    }
}
