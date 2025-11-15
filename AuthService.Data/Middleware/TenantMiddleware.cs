using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Data.Middleware
{
    //public class TenantMiddleware
    //{
    //    private readonly RequestDelegate _next;

    //    public TenantMiddleware(RequestDelegate next) => _next = next;

    //    public async Task Invoke(HttpContext context, ApplicationDbContext db)
    //    {
    //        var domain = context.Request.Host.Host;
    //        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Domain == domain);
    //        context.Items["TenantId"] = tenant?.Id;
    //        await _next(context);
    //    }
    //}
    public class TenantMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string tenantDomain = null;

            // 1. Check custom header
            if (context.Request.Headers.TryGetValue("X-Tenant-Domain", out var headerValue))
            {
                tenantDomain = headerValue.ToString();
            }

            // 2. Check subdomain (e.g., tenant1.example.com)
            else if (context.Request.Host.HasValue)
            {
                var host = context.Request.Host.Host;
                var segments = host.Split('.');
                if (segments.Length >= 3) // e.g., tenant1.example.com
                {
                    tenantDomain = segments[0];
                }
            }

            // 3. Inject into HttpContext.Items
            if (!string.IsNullOrEmpty(tenantDomain))
            {
                context.Items["TenantDomain"] = tenantDomain;
            }

            await _next(context);
        }
    }
}
