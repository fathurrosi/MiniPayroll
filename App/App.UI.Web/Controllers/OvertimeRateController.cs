using App.Application.Interfaces.Services.Payroll;
using App.Domain.Models;
using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    [Route("OvertimeRate")]
    public class OvertimeRateController : BaseController
    {
        private readonly IOvertimeRateService _overtimeRateService;
        private readonly ILogger<OvertimeRateController> _logger;

        public OvertimeRateController(
            IOvertimeRateService overtimeRateService,
            ILogger<OvertimeRateController> logger)
        {
            _overtimeRateService = overtimeRateService;
            _logger = logger;
        }

        [HttpGet("/OvertimeRate")]
        [HttpGet("/OvertimeRate/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Index()
        {
            var model = new PageModel<OvertimeRateDto> { Title = "Overtime Rate Setting" };
            model.Item = new OvertimeRateDto { IsActive = true };
            return View(model);
        }

        [HttpPost("GetList")]
        public async Task<IActionResult> GetList([FromBody] DataTableRequest model)
        {
            try
            {
                var result = await _overtimeRateService.GetPagedAsync(model);
                return Json(new
                {
                    draw = model.Draw,
                    recordsTotal = result.TotalCount,
                    recordsFiltered = result.TotalFilteredCount,
                    data = result.Items
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OvertimeRate list");
                return StatusCode(500, new
                {
                    draw = model.Draw,
                    recordsTotal = 0,
                    recordsFiltered = 0,
                    data = Array.Empty<object>()
                });
            }
        }

        [HttpGet("GetData")]
        public async Task<IActionResult> GetData(int id)
        {
            try
            {
                var result = await _overtimeRateService.GetByIdAsync(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OvertimeRate ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("SaveAsync")]
        public async Task<IActionResult> SaveAsync(PageModel<OvertimeRateDto> model)
        {
            try
            {
                if (model?.Item == null)
                    return Json(ActionResponse.Fail("Request data is missing or invalid."));

                var result = await _overtimeRateService.SaveAsync(model.Item);
                return result != null
                    ? Json(ActionResponse.Ok("Overtime Rate saved successfully."))
                    : Json(ActionResponse.Fail("Failed to save Overtime Rate."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving OvertimeRate");
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _overtimeRateService.DeleteAsync(id);
                return result > 0
                    ? Ok(ActionResponse.Ok("Overtime Rate deleted successfully."))
                    : Ok(ActionResponse.Fail("Failed to delete Overtime Rate."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting OvertimeRate ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
    }
}

