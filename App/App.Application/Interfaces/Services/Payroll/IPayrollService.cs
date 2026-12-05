using App.Domain.Models.Dto;

namespace App.Application.Interfaces.Services.Payroll
{
    public interface IPayrollService
    {
        Task<PayrollResultDto> CalculateAsync(PayrollEmployeeDto input, int year, int month);
        decimal CalculatePPh21(decimal pkpAnnual);
        PayrollResultDto CalculatePayroll(PayrollEmployeeDto input);
        Task RunPayroll(int year, int month);
        Task LockPayroll(int payrollRunId);
    }
}

