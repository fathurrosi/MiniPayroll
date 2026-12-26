using App.Application.Interfaces.Services;
using App.Infrastructure.Services;
using App.UI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace App.UI.Web.Controllers
{
    [Authorize]
    public class HomeController : BaseController
    {
        private readonly IContextService _contextService;

        public HomeController(IContextService contextService)
        {
            _contextService = contextService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult SetActiveCompany(Guid? companyProfileId, string? returnUrl = null)
        {
            if (!_contextService.IsSuperAdmin)
                return Forbid();

            if (companyProfileId.HasValue && companyProfileId.Value != Guid.Empty)
            {
                Response.Cookies.Append(
                    ContextService.ActiveCompanyCookieName,
                    companyProfileId.Value.ToString(),
                    new CookieOptions
                    {
                        HttpOnly = true,
                        IsEssential = true,
                        SameSite = SameSiteMode.Lax,
                        Expires = DateTimeOffset.UtcNow.AddDays(30)
                    });
            }
            else
            {
                Response.Cookies.Delete(ContextService.ActiveCompanyCookieName);
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
