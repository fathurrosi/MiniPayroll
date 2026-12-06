using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;

namespace App.Application.Interfaces.Services.Payroll
{
    public interface IOvertimeService
    {
        Task<PagedResponse<OvertimeDto>> GetPagedAsync(DataTableRequest model);
        Task<PagedResponse<OvertimeDto>> GetPagedApprovalAsync(DataTableRequest model, string? statusFilter = null);
        Task<OvertimeDto?> GetByIdAsync(int id);
        Task<OvertimeDto> SaveAsync(OvertimeDto model, bool submitImmediately = false);
        Task<int> DeleteAsync(int id);
        Task<OvertimeDto> SubmitAsync(int id);
        Task<OvertimeDto> ProcessApprovalAsync(int id, bool isApproved);
    }
}

