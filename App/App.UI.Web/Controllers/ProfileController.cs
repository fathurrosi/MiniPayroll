using App.Application.Interfaces.Services.Masters;
using App.Domain.Enums;
using App.Domain.Models;
using App.Domain.Models.Dto.Masters;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    public class ProfileController : BaseController
    {
        private readonly IProfileService _profileService;
        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        #region Profile
        public IActionResult Index()
        {
            var model = new PageModel<ProfileDto>() { Title = "Profile" };
            model.Item = new ProfileDto();
            return View(model);
        }

        public async Task<IActionResult> Info(Guid id)
        {
            var model = new PageModel<ProfileDto>() { Title = "Profile" };
            var item = id == Guid.Empty ? null : await _profileService.GetByIdAsync(id);
            if (item == null)
                item = new ProfileDto();
            model.Item = item;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> GetList([FromBody] DataTableRequest model)
        {
            try
            {
                var result = await _profileService.GetPagedAsync(model);

                return Json(new
                {
                    draw = model.Draw,
                    recordsTotal = result.TotalCount,
                    recordsFiltered = result.TotalFilteredCount,
                    data = result.Items
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    draw = model.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = Array.Empty<object>()
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetData(Guid id)
        {
            try
            {
                var model = await _profileService.GetByIdAsync(id);
                return Json(model);
            }
            catch (Exception ex)
            {
                return Json(ActionResponse.Fail(ex.Message));
            }

        }


        [HttpDelete]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (!IsSuperAdmin)
                return Json(ActionResponse.Fail("Hanya Super Admin yang dapat menghapus Company."));

            if (id == Guid.Empty)
                return BadRequest("model ID is required");

            try
            {
                var result = await _profileService.DeleteAsync(id);
                if (result > 0)
                    return Ok(ActionResponse.Ok($"model {id} deleted successfully"));

                return Ok(ActionResponse.Fail("Failed to delete model"));
            }
            catch (Exception ex)
            {
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Add(PageModel<ProfileDto> model)
        {
            try
            {
                if (!IsSuperAdmin && model.Mode == FormMode.Create)
                    return Json(ActionResponse.Fail("Hanya Super Admin yang dapat menambah Company baru."));

                if (model.Mode == FormMode.Create && model.Item.CompanyProfileId != Guid.Empty)
                {
                    var existingItem = await _profileService.GetByIdAsync(model.Item.CompanyProfileId);
                    if (existingItem != null) return Json(ActionResponse.Fail($"model {model.Item.CompanyProfileId} already exist!"));
                }
                var result = await _profileService.SaveAsync(model.Item);
                return (result != null) ? Json(ActionResponse.Ok("model saved successfully")) : Json(ActionResponse.Fail("model saved failed"));
            }
            catch (Exception ex)
            {
                return Json(ActionResponse.Fail(ex.Message));
            }
        }


        #endregion

    }
}
