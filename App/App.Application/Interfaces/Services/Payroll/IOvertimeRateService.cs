using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;

namespace App.Application.Interfaces.Services.Payroll
{
    public interface IOvertimeRateService
    {
        Task<PagedResponse<OvertimeRateDto>> GetPagedAsync(DataTableRequest model);
        Task<List<OvertimeRateDto>> GetListAsync();
        Task<OvertimeRateDto?> GetByIdAsync(int id);
        Task<OvertimeRateDto> SaveAsync(OvertimeRateDto model);
        Task<int> DeleteAsync(int id);
    }
}

