using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using System.Net;

namespace AuthService.Core.Services
{
    public interface IUrlHelperService
    {
        string GenerateEmailConfirmationLink(string userId, string token);
        string GeneratePasswordResetLink(string userId, string token);
    }

    public class UrlHelperService : IUrlHelperService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IUrlHelperFactory _urlHelperFactory;

        public UrlHelperService(IHttpContextAccessor httpContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            _httpContextAccessor = httpContextAccessor;
            _urlHelperFactory = urlHelperFactory;
        }

        private IUrlHelper GetUrlHelper()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
                throw new InvalidOperationException("No active HTTP context.");

            var actionContext = new ActionContext
            {
                HttpContext = httpContext,
                RouteData = httpContext.GetRouteData(),
                ActionDescriptor = new ActionDescriptor()
            };

            return _urlHelperFactory.GetUrlHelper(actionContext);
        }

        public string GenerateEmailConfirmationLink(string userId, string token)
        {
            var urlHelper = GetUrlHelper();
            return urlHelper.Action("ConfirmEmail", "Auth", new
            {
                userId,
                token = WebUtility.UrlEncode(token)
            }, protocol: "https") ?? string.Empty;
        }

        public string GeneratePasswordResetLink(string userId, string token)
        {
            var urlHelper = GetUrlHelper();
            return urlHelper.Action("ResetPassword", "Auth", new
            {
                userId,
                token = WebUtility.UrlEncode(token)
            }, protocol: "https") ?? string.Empty;
        }
    }
}
