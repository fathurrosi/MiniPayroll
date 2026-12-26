using App.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace App.Infrastructure.Services
{
    public class ContextService : IContextService
    {
        public const string ActiveCompanyCookieName = "app_active_company";
        private readonly IHttpContextAccessor _accessor;

        public ContextService(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        private HttpContext? HttpContext => _accessor.HttpContext;

        public bool IsAuthenticated =>
            HttpContext?.User?.Identity?.IsAuthenticated ?? false;

        public string? Username =>
            HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value;

        public string? IpAddress =>
            HttpContext?.Connection?.RemoteIpAddress?.ToString();

        public string? UserAgent =>
            HttpContext?.Request?.Headers["User-Agent"].ToString();

        public string? Email =>
            HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value;

        public bool IsSuperAdmin =>
            bool.TryParse(HttpContext?.User?.FindFirst("IsSuperAdmin")?.Value, out var isSuper) && isSuper;

        public Guid? CompanyProfileId =>
            Guid.TryParse(HttpContext?.User?.FindFirst("CompanyProfileId")?.Value, out var id) ? id : null;

        public Guid? BranchId =>
            Guid.TryParse(HttpContext?.User?.FindFirst("BranchId")?.Value, out var id) ? id : null;

        public Guid? ActiveCompanyProfileId
        {
            get
            {
                if (!IsSuperAdmin)
                    return CompanyProfileId;

                var cookieVal = HttpContext?.Request?.Cookies[ActiveCompanyCookieName];
                if (Guid.TryParse(cookieVal, out var selectedId))
                    return selectedId;

                return null; // null = All Companies for SuperAdmin
            }
        }
    }
}
