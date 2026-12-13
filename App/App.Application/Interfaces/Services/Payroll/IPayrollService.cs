using App.Domain.Models.Dto;
using App.Domain.Models.Dto.Payroll;

namespace App.Application.Interfaces.Services.Payroll
{
    public interface IPayrollService
    {
        Task<PayrollResultDto> CalculateAsync(PayrollEmployeeDto input, int year, int month);
        decimal CalculatePPh21(decimal pkpAnnual);
        PayrollResultDto CalculatePayroll(PayrollEmployeeDto input);
        Task RunPayroll(int year, int month);
        Task LockPayroll(int payrollRunId);
        Task<List<PayrollRunDto>> GetPayrollRunsAsync();
        Task<List<PayrollResultDto>> GetPayrollResultsAsync(int payrollRunId);
        Task<PayslipDetailDto?> GetPayslipDetailAsync(int payrollResultId);
    }
}

