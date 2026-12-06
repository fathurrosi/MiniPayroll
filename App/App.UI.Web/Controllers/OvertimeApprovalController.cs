using App.Application.Interfaces.Services.Payroll;
using App.Domain.Models;
using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    [Route("OvertimeApproval")]
    public class OvertimeApprovalController : BaseController
    {
        private readonly IOvertimeService _overtimeService;
        private readonly ILogger<OvertimeApprovalController> _logger;

        public OvertimeApprovalController(
            IOvertimeService overtimeService,
            ILogger<OvertimeApprovalController> logger)
        {
            _overtimeService = overtimeService;
            _logger = logger;
        }

        [HttpGet("/OvertimeApproval")]
        [HttpGet("/OvertimeApproval/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Index()
        {
            var model = new PageModel<OvertimeDto> { Title = "Overtime Approval" };
            model.Item = new OvertimeDto();
            return View(model);
        }

        [HttpPost("GetList")]
        public async Task<IActionResult> GetList([FromBody] DataTableRequest model, [FromQuery] string? status = "pending")
        {
            try
            {
                var result = await _overtimeService.GetPagedApprovalAsync(model, status);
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
                _logger.LogError(ex, "Error getting Overtime Approval list");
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
                _logger.LogError(ex, "Error retrieving Overtime Approval data ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("Approve")]
        public async Task<IActionResult> Approve(int id)
        {
            if (id <= 0)
                return Json(ActionResponse.Fail("Invalid Overtime Request ID."));

            try
            {
                await _overtimeService.ProcessApprovalAsync(id, true);
                return Json(ActionResponse.Ok("Overtime Request approved and calculated successfully."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving Overtime Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("Reject")]
        public async Task<IActionResult> Reject(int id)
        {
            if (id <= 0)
                return Json(ActionResponse.Fail("Invalid Overtime Request ID."));

            try
            {
                await _overtimeService.ProcessApprovalAsync(id, false);
                return Json(ActionResponse.Ok("Overtime Request rejected successfully."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting Overtime Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
    }
}

