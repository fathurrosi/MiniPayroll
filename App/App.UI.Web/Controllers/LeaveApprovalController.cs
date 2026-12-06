using App.Application.Interfaces.Services.Leave;
using App.Domain.Models;
using App.Domain.Models.Dto.Leave;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    [Route("LeaveApproval")]
    public class LeaveApprovalController : BaseController
    {
        private readonly ILeaveService _leaveService;
        private readonly ILogger<LeaveApprovalController> _logger;

        public LeaveApprovalController(
            ILeaveService leaveService,
            ILogger<LeaveApprovalController> logger)
        {
            _leaveService = leaveService;
            _logger = logger;
        }

        [HttpGet("/LeaveApproval")]
        [HttpGet("/LeaveApproval/Index")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Index()
        {
            var model = new PageModel<LeaveDto> { Title = "Leave Approval" };
            model.Item = new LeaveDto();
            return View(model);
        }

        [HttpPost("GetList")]
        public async Task<IActionResult> GetList([FromBody] DataTableRequest model, [FromQuery] string? status = "pending")
        {
            try
            {
                var result = await _leaveService.GetPagedApprovalAsync(model, status);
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
                _logger.LogError(ex, "Error getting Leave Approval list");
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
        public async Task<IActionResult> GetData(long id)
        {
            try
            {
                var result = await _leaveService.GetByCodeAsync(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving Leave Approval data for ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("Approve")]
        public async Task<IActionResult> Approve(long id)
        {
            if (id <= 0)
                return Json(ActionResponse.Fail("Invalid Leave Request ID."));

            try
            {
                await _leaveService.ProcessApprovalAsync(id, true);
                return Json(ActionResponse.Ok("Leave Request approved successfully."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving Leave Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost("Reject")]
        public async Task<IActionResult> Reject(long id)
        {
            if (id <= 0)
                return Json(ActionResponse.Fail("Invalid Leave Request ID."));

            try
            {
                await _leaveService.ProcessApprovalAsync(id, false);
                return Json(ActionResponse.Ok("Leave Request rejected successfully."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting Leave Request ID {Id}", id);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
    }
}
