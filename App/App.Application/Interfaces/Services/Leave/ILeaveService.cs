using App.Domain.Models.Dto.Leave;
using App.Domain.Models.Dto.Masters;
using App.Domain.Models.Request;
using App.Domain.Models.Response;

namespace App.Application.Interfaces.Services.Leave
{
    public interface ILeaveService
    {
        Task<PagedResponse<LeaveDto>> GetPagedAsync(DataTableRequest model);
        Task<PagedResponse<LeaveDto>> GetPagedApprovalAsync(DataTableRequest model, string? statusFilter = null);
        Task<List<LeaveDto>> GetListAsync();
        Task<LeaveDto> SaveAsync(LeaveDto leaveDto);
        Task<LeaveDto> ProcessApprovalAsync(long id, bool isApproved);
        Task<int> DeleteAsync(long Id);
        Task<LeaveDto> GetByCodeAsync(long Id);
    }
}
