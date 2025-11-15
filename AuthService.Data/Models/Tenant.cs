namespace AuthService.Data.Models
{
    public class Tenant
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Domain { get; set; }
        public bool IsActive { get; set; }

        public ICollection<FeatureFlag> FeatureFlags { get; set; }
        public ICollection<SubscriptionPlan> SubscriptionPlans { get; set; }
    }
}
