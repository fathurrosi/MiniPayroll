using App.Application.Interfaces.Services.Masters;
using App.Application.Interfaces.Services.Payroll;
using App.Domain.Models;
using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    [Route("OvertimeRequest")]
    public class OvertimeRequestController : BaseController
    {
        private readonly IOvertimeService _overtimeService;
        private readonly IEmployeeService _employeeService;
        private readonly IOvertimeTypeService _overtimeTypeService;
        private readonly ILogger<OvertimeRequestController> _logger;

        public OvertimeRequestController(
            IOvertimeService overtimeService,
            IEmployeeService employeeService,
            IOvertimeTypeService overtimeTypeService,
            ILogger<OvertimeRequestController> logger)
        {
            _overtimeService = overtimeService;
            _employeeService = employeeService;
            _overtimeTypeService = overtimeTypeService;
            _logger = logger;
        }

        [HttpGet("/OvertimeRequest")]
        [HttpGet("/OvertimeRequest/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Index()
        {
            var model = new PageModel<OvertimeDto> { Title = "Overtime Request" };
            model.Item = new OvertimeDto();
            return View(model);
        }

        [HttpPost("GetList")]
        public async Task<IActionResult> GetList([FromBody] DataTableRequest model)
        {
            try
            {
                var result = await _overtimeService.GetPagedAsync(model);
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
                _logger.LogError(ex, "Error getting Overtime Request list");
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
                var result = await _overtimeService.GetByIdAsync(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving Overtime Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("SaveAsync")]
        public async Task<IActionResult> SaveAsync(PageModel<OvertimeDto> model, bool submitImmediately = false)
        {
            try
            {
                if (model?.Item == null)
                    return Json(ActionResponse.Fail("Request data is missing or invalid."));

                if (model.Item.EmployeeId <= 0)
                    return Json(ActionResponse.Fail("Please select a valid Employee."));

                if (model.Item.EndTime <= model.Item.StartTime)
                    return Json(ActionResponse.Fail("End Time must be later than Start Time."));

                if (string.IsNullOrWhiteSpace(model.Item.Reason))
                    return Json(ActionResponse.Fail("Reason is mandatory."));

                var result = await _overtimeService.SaveAsync(model.Item, submitImmediately);
                return result != null
                    ? Json(ActionResponse.Ok(submitImmediately
                        ? "Overtime Request submitted successfully."
                        : "Overtime Request saved as draft."))
                    : Json(ActionResponse.Fail("Failed to save Overtime Request."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Overtime Request ID {Id}", model?.Item?.Id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("Submit")]
        public async Task<IActionResult> Submit(int id)
        {
            if (id <= 0)
                return Json(ActionResponse.Fail("Invalid Overtime Request ID."));

            try
            {
                await _overtimeService.SubmitAsync(id);
                return Json(ActionResponse.Ok("Overtime Request submitted for approval."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting Overtime Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpDelete("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _overtimeService.DeleteAsync(id);
                if (result > 0)
                    return Ok(ActionResponse.Ok("Overtime Request deleted successfully."));

                return Ok(ActionResponse.Fail("Failed to delete Overtime Request."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting Overtime Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpGet("GetEmployeeDropdown")]
        public async Task<IActionResult> GetEmployeeDropdown(string? searchTerm)
        {
            var list = await _employeeService.GetListAsync();
            var result = list
                .Where(x => string.IsNullOrEmpty(searchTerm) ||
                       (x.FullName != null && x.FullName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)) ||
                       (x.EmployeeCode != null && x.EmployeeCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
                .Select(x => new { id = x.EmployeeId, text = $"[{x.EmployeeCode}] {x.FullName}" })
                .ToList();
            return Json(result);
        }

        [HttpGet("GetOvertimeTypeDropdown")]
        public async Task<IActionResult> GetOvertimeTypeDropdown(string? searchTerm)
        {
            var list = await _overtimeTypeService.GetListAsync();
            var result = list
                .Where(x => x.IsActive &&
                       (string.IsNullOrEmpty(searchTerm) ||
                       (x.OvertimeName != null && x.OvertimeName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)) ||
                       (x.OvertimeCode != null && x.OvertimeCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))))
                .Select(x => new { id = x.OvertimeCode, text = $"[{x.OvertimeCode}] {x.OvertimeName}" })
                .ToList();
            return Json(result);
        }
    }
}

