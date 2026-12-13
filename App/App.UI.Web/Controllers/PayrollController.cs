using App.Application.Interfaces.Services.Payroll;
using App.Domain.Models;
using App.Domain.Models.Dto.Masters;
using App.Domain.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace App.UI.Web.Controllers
{
    public class PayrollController : BaseController
    {
        private readonly IPayrollService _payrollService;
        private readonly ILogger<PayrollController> _logger;

        public PayrollController(
            IPayrollService payrollService,
            ILogger<PayrollController> logger)
        {
            _payrollService = payrollService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Proccess()
        {
            return View("Index");
        }

        public async Task<IActionResult> Payslip(int id)
        {
            var detail = await _payrollService.GetPayslipDetailAsync(id);
            if (detail == null)
                return RedirectToAction(nameof(Index));

            return View(detail);
        }

        [HttpGet]
        public async Task<IActionResult> GetRuns()
        {
            try
            {
                var runs = await _payrollService.GetPayrollRunsAsync();
                return Json(ActionResponse.Ok(runs));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load payroll runs.");
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetResults(int payrollRunId)
        {
            if (payrollRunId <= 0)
                return Json(ActionResponse.Fail("Payroll Run ID tidak valid."));

            try
            {
                var results = await _payrollService.GetPayrollResultsAsync(payrollRunId);
                return Json(ActionResponse.Ok(results));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load payroll results for run {PayrollRunId}.", payrollRunId);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Run(int year, int month)
        {
            try
            {
                await _payrollService.RunPayroll(year, month);
                return Json(ActionResponse.Ok($"Payroll periode {month:D2}/{year} berhasil diproses."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to run payroll for {Month}/{Year}.", month, year);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Lock(int payrollRunId)
        {
            if (payrollRunId <= 0)
                return Json(ActionResponse.Fail("Payroll Run ID tidak valid."));

            try
            {
                await _payrollService.LockPayroll(payrollRunId);
                return Json(ActionResponse.Ok("Payroll berhasil dikunci (LOCKED)."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to lock payroll run {PayrollRunId}.", payrollRunId);
                return Json(ActionResponse.Fail(ex.Message));
            }
        }
    }
}
