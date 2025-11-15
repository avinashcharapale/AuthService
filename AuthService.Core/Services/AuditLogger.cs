using AuthService.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Core.Services
{
    public interface IAuditLogger
    {
        Task LogAsync(string? userId, Guid? tenantId, string action, string description);
    }
    public class AuditLogger : IAuditLogger
    {
        private readonly ApplicationDbContext _dbContext;

        public AuditLogger(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task LogAsync(string? userId, Guid? tenantId, string action, string description)
        {
            var log = new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TenantId = tenantId,
                Action = action,
                Description = description,
                Timestamp = DateTime.UtcNow,
                IpAddress = "127.0.0.1" // Replace with actual IP if available
            };

            _dbContext.AuditLogs.Add(log);
            await _dbContext.SaveChangesAsync();
        }
    }
}