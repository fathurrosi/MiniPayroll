using App.Application.Interfaces.Repositories;
using App.Application.Interfaces.Services;
using App.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.UI.Web.Components
{
    public class HeaderViewComponent : ViewComponent
    {
        private readonly IUserService _userService;
        private readonly IContextService _contextService;
        private readonly IGenericRepository<TblCompanyProfile> _companyRepo;

        public HeaderViewComponent(
            IUserService userService,
            IContextService contextService,
            IGenericRepository<TblCompanyProfile> companyRepo)
        {
            _userService = userService;
            _contextService = contextService;
            _companyRepo = companyRepo;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userService.GetUserAsync();
            var companies = await _companyRepo.Query()
                .IgnoreQueryFilters()
                .Where(c => c.IsActive)
                .OrderBy(c => c.CompanyName)
                .Select(c => new { c.CompanyProfileId, c.CompanyName })
                .ToListAsync();

            ViewBag.IsSuperAdmin = _contextService.IsSuperAdmin;
            ViewBag.ActiveCompanyId = _contextService.ActiveCompanyProfileId;
            ViewBag.Companies = companies;

            var activeCompany = _contextService.ActiveCompanyProfileId.HasValue
                ? companies.FirstOrDefault(c => c.CompanyProfileId == _contextService.ActiveCompanyProfileId.Value)
                : null;
            ViewBag.ActiveCompanyName = activeCompany?.CompanyName
                ?? (_contextService.IsSuperAdmin ? "All Companies" : "Unassigned Company");

            return View("~/Views/Shared/Layout/Header.cshtml", user);
        }
    }
}
